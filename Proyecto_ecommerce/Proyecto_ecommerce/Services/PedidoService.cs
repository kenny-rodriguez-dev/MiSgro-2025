using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Proyecto_ecommerce.Data;
using Proyecto_ecommerce.Dtos;
using Proyecto_ecommerce.Models;

namespace Proyecto_ecommerce.Services
{
    // Reglas de los pedidos: calcular el carrito, comprar, enviar y cancelar.
    // El controlador solo recibe la petición y responde; las decisiones se toman aquí
    public class PedidoService
    {
        private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

        private readonly AppDbContext _db;
        private readonly IEmailService _correo;
        private readonly IPayPalService _paypal;

        public PedidoService(AppDbContext db, IEmailService correo, IPayPalService paypal)
        {
            _db = db;
            _correo = correo;
            _paypal = paypal;
        }

        // Calcula cuánto cuesta el carrito, sin comprar nada
        public async Task<Desglose> CotizarAsync(int userId, string? codigoCupon) => (await PrepararAsync(userId, codigoCupon)).Cuentas;

        // Convierte el carrito en un pedido. Todo pasa dentro de una transacción: si algo falla, no se guarda nada
        public async Task<int> ComprarAsync(CheckoutRequest datos, string urlApi)
        {
            var usuario = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == datos.UserId)
                ?? throw new ReglaDeNegocioException("Usuario no encontrado.");

            // La estrategia repite el bloque completo si la conexión con la base se corta un momento
            var estrategia = _db.Database.CreateExecutionStrategy();
            var (pedido, compra, envio, cliente) = await estrategia.ExecuteAsync(async () =>
            {
                _db.ChangeTracker.Clear();
                await using var transaccion = await _db.Database.BeginTransactionAsync();

                var compra = await PrepararAsync(datos.UserId, datos.CouponCode);
                await ReservarAsync(compra);

                var pedido = CrearPedido(datos, compra);
                _db.Orders.Add(pedido);
                await _db.SaveChangesAsync();

                var (envio, cliente) = GuardarDatosDeEntrega(datos, pedido.Id);
                await _db.CartItems.Where(c => c.UserId == datos.UserId).ExecuteDeleteAsync();
                await _db.SaveChangesAsync();

                // El cobro va al final: si PayPal lo rechaza, se devuelve el stock y el pedido no queda guardado
                if (datos.PaymentMethod == "PayPal" && !string.IsNullOrEmpty(datos.PayPalOrderId))
                {
                    pedido.PaymentReference = await _paypal.CobrarAsync(datos.PayPalOrderId, compra.Cuentas.Total);
                    await _db.SaveChangesAsync();
                }

                await transaccion.CommitAsync();
                return (pedido, compra, envio, cliente);
            });

            var lineas = compra.Lineas.Select(l => new LineaDeCompra(l.Producto.Name, l.Producto.ImageUrl, l.Precio, l.Cantidad));
            await _correo.SendEmailAsync(usuario.Email, $"Confirmación de compra #{pedido.Id}",
                PlantillasCorreo.Compra(usuario.FirstName, pedido.Id, HoraEcuador.Desde(pedido.CreatedAt), lineas, compra.Cuentas, envio, cliente, urlApi));
            return pedido.Id;
        }

        // Marca un pedido como enviado. Devuelve el pedido para poder avisar al cliente
        public async Task<Order> EnviarAsync(int pedidoId, string llegada)
        {
            // Solo cambia si sigue pendiente: así dos personas no pueden procesar el mismo pedido a la vez
            var cambiados = await _db.Orders
                .Where(o => o.Id == pedidoId && o.Status == EstadoPedido.Pendiente)
                .ExecuteUpdateAsync(o => o
                    .SetProperty(p => p.Status, EstadoPedido.Enviado)
                    .SetProperty(p => p.ShippingEta, llegada));
            return await ResultadoDelCambioAsync(pedidoId, cambiados);
        }

        // Cancela un pedido y devuelve sus productos al stock
        public async Task<Order> CancelarAsync(int pedidoId, string motivo)
        {
            var estrategia = _db.Database.CreateExecutionStrategy();
            var cambiados = await estrategia.ExecuteAsync(async () =>
            {
                await using var transaccion = await _db.Database.BeginTransactionAsync();
                var filas = await _db.Orders
                    .Where(o => o.Id == pedidoId && o.Status == EstadoPedido.Pendiente)
                    .ExecuteUpdateAsync(o => o
                        .SetProperty(p => p.Status, EstadoPedido.Cancelado)
                        .SetProperty(p => p.CancelReason, motivo));

                if (filas > 0)
                {
                    var lineas = await _db.OrderItems.AsNoTracking().Where(i => i.OrderId == pedidoId).ToListAsync();
                    foreach (var linea in lineas)
                        await _db.Products
                            .Where(p => p.Id == linea.ProductId)
                            .ExecuteUpdateAsync(p => p.SetProperty(x => x.Stock, x => x.Stock + linea.Quantity));
                }
                await transaccion.CommitAsync();
                return filas;
            });
            return await ResultadoDelCambioAsync(pedidoId, cambiados);
        }

        private async Task<Order> ResultadoDelCambioAsync(int pedidoId, int cambiados)
        {
            var pedido = await _db.Orders.AsNoTracking().Include(o => o.User).FirstOrDefaultAsync(o => o.Id == pedidoId)
                ?? throw new ReglaDeNegocioException("Pedido no encontrado.");
            if (cambiados == 0)
                throw new ReglaDeNegocioException($"Este pedido ya está en estado \"{pedido.Status}\" y no se puede cambiar.");
            return pedido;
        }

        // Una línea del carrito con su producto y su precio ya con descuento
        private record Linea(Product Producto, int Cantidad, decimal Precio);
        private record Compra(List<Linea> Lineas, Desglose Cuentas, Coupon? Cupon);

        // Lee el carrito, comprueba el stock y el cupón, y hace las cuentas
        private async Task<Compra> PrepararAsync(int userId, string? codigoCupon)
        {
            var carrito = await (from c in _db.CartItems.AsNoTracking()
                                 join p in _db.Products.AsNoTracking() on c.ProductId equals p.Id
                                 where c.UserId == userId
                                 orderby p.Id // Siempre en el mismo orden, para que dos compras a la vez no se bloqueen entre sí
                                 select new { Producto = p, c.Quantity }).ToListAsync();
            if (carrito.Count == 0) throw new ReglaDeNegocioException("Tu carrito está vacío.");

            var ajustes = await _db.Settings.AsNoTracking().FirstOrDefaultAsync() ?? new Setting();
            var extras = await _db.ExtraTaxes.AsNoTracking().Where(e => e.IsActive).ToListAsync();

            var lineas = new List<Linea>();
            foreach (var item in carrito)
            {
                if (item.Quantity < 1) throw new ReglaDeNegocioException($"La cantidad de {item.Producto.Name} no es válida.");
                if (item.Producto.Stock < item.Quantity) throw SinStock(item.Producto);
                lineas.Add(new Linea(item.Producto, item.Quantity, CalculadoraPedido.PrecioFinal(item.Producto, ajustes.GlobalDiscountPercent)));
            }

            Coupon? cupon = null;
            if (!string.IsNullOrWhiteSpace(codigoCupon))
            {
                var codigo = codigoCupon.Trim().ToUpperInvariant();
                cupon = await _db.Coupons.AsNoTracking().FirstOrDefaultAsync(c => c.Code == codigo);
                var motivo = CalculadoraPedido.MotivoCuponInvalido(cupon, lineas.Sum(l => l.Precio * l.Cantidad), DateTime.UtcNow);
                if (motivo != null) throw new ReglaDeNegocioException(motivo);
            }

            return new Compra(lineas, CalculadoraPedido.Calcular(lineas.Select(l => (l.Precio, l.Cantidad)), ajustes, extras, cupon), cupon);
        }

        // Descuenta el stock y cuenta el uso del cupón. La condición y la resta van en una sola orden SQL:
        // si dos personas compran la última unidad a la vez, solo una lo consigue
        private async Task ReservarAsync(Compra compra)
        {
            foreach (var linea in compra.Lineas)
            {
                var filas = await _db.Products
                    .Where(p => p.Id == linea.Producto.Id && p.Stock >= linea.Cantidad)
                    .ExecuteUpdateAsync(p => p.SetProperty(x => x.Stock, x => x.Stock - linea.Cantidad));
                if (filas == 0) throw SinStock(linea.Producto);
            }

            if (compra.Cupon != null)
            {
                var filas = await _db.Coupons
                    .Where(c => c.Id == compra.Cupon.Id && c.IsActive && (c.MaxUses == null || c.UsedCount < c.MaxUses))
                    .ExecuteUpdateAsync(c => c.SetProperty(x => x.UsedCount, x => x.UsedCount + 1));
                if (filas == 0) throw new ReglaDeNegocioException("Ese cupón ya se usó el máximo de veces.");
            }
        }

        private static ReglaDeNegocioException SinStock(Product producto) => new($"No hay suficiente stock de {producto.Name}.");

        private static Order CrearPedido(CheckoutRequest datos, Compra compra)
        {
            var cuentas = compra.Cuentas;
            return new Order
            {
                UserId = datos.UserId,
                Status = EstadoPedido.Pendiente,
                Subtotal = cuentas.Subtotal,
                DiscountAmount = cuentas.Descuento,
                CouponCode = cuentas.Cupon,
                TaxRate = cuentas.TasaIva,
                TaxAmount = cuentas.Iva,
                ExtraTaxTotal = cuentas.TotalImpuestosExtra,
                ExtraTaxesDetail = JsonSerializer.Serialize(cuentas.ImpuestosExtra, Json),
                ShippingCost = cuentas.Envio,
                TotalAmount = cuentas.Total,
                PaymentMethod = datos.PaymentMethod,
                OrderItems = compra.Lineas.Select(l => new OrderItem { ProductId = l.Producto.Id, Quantity = l.Cantidad, Price = l.Precio }).ToList(),
            };
        }

        // Copia los datos de entrega al pedido, para que no cambien si después el cliente edita su dirección
        private (OrderShipping?, OrderClient?) GuardarDatosDeEntrega(CheckoutRequest datos, int pedidoId)
        {
            OrderShipping? envio = null;
            OrderClient? cliente = null;
            if (datos.Shipping is { } s)
            {
                envio = new OrderShipping { OrderId = pedidoId, FirstName = s.FirstName, LastName = s.LastName, Country = s.Country, Province = s.Province, City = s.City, PostalCode = s.PostalCode, AddressLine = s.AddressLine };
                _db.OrderShippings.Add(envio);
            }
            if (datos.Billing is { } b)
                _db.OrderBillings.Add(new OrderBilling { OrderId = pedidoId, Country = b.Country, Region = b.Region, City = b.City, AddressLine1 = b.AddressLine1, AddressLine2 = b.AddressLine2 ?? "" });
            if (datos.Client is { } c)
            {
                cliente = new OrderClient { OrderId = pedidoId, FirstName = c.FirstName, LastName = c.LastName, CompanyName = c.CompanyName ?? "", Phone = c.Phone, Email = c.Email, Identification = c.Identification, OrderNotes = c.OrderNotes ?? "" };
                _db.OrderClients.Add(cliente);
            }
            return (envio, cliente);
        }
    }
}
