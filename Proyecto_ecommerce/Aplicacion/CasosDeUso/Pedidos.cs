using System.Text.Json;
using Aplicacion.Correos;
using Aplicacion.Dtos;
using Aplicacion.Puertos.Entrada;
using Aplicacion.Puertos.Salida;
using Dominio.Entidades;
using Dominio.Reglas;

namespace Aplicacion.CasosDeUso
{
    // Reglas de los pedidos: calcular el carrito, comprar, consultar, enviar y cancelar.
    // El controlador solo recibe la petición y responde. Las decisiones se toman aquí
    public class Pedidos : IPedidos
    {
        private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

        private readonly IRepositorioPedidos _pedidos;
        private readonly IRepositorioCarrito _carrito;
        private readonly IRepositorioProductos _productos;
        private readonly IRepositorioCupones _cupones;
        private readonly IRepositorioAjustes _ajustes;
        private readonly IRepositorioUsuarios _usuarios;
        private readonly IUnidadDeTrabajo _trabajo;
        private readonly IEmailService _correo;
        private readonly IPayPalService _paypal;
        private readonly PrivacidadDemo _privacidad;

        public Pedidos(IRepositorioPedidos pedidos, IRepositorioCarrito carrito, IRepositorioProductos productos, IRepositorioCupones cupones,
            IRepositorioAjustes ajustes, IRepositorioUsuarios usuarios, IUnidadDeTrabajo trabajo, IEmailService correo, IPayPalService paypal, PrivacidadDemo privacidad)
        {
            _pedidos = pedidos;
            _carrito = carrito;
            _productos = productos;
            _cupones = cupones;
            _ajustes = ajustes;
            _usuarios = usuarios;
            _trabajo = trabajo;
            _correo = correo;
            _paypal = paypal;
            _privacidad = privacidad;
        }

        // COMPRAR -----------------------------------------

        // Calcula cuánto cuesta el carrito, sin comprar nada. El carrito y el pago usan estas mismas cifras
        public async Task<Desglose> CotizarAsync(int userId, string? cupon) => (await PrepararAsync(userId, cupon)).Cuentas;

        // La página la usa para saber si debe mostrar el botón de PayPal
        public string? ClavePublicaDePayPal => _paypal.ClientId;

        // El monto se calcula con el carrito guardado: el navegador no puede cambiarlo
        public async Task<string> CrearOrdenDePayPalAsync(int userId, string? cupon) =>
            await _paypal.CrearOrdenAsync((await CotizarAsync(userId, cupon)).Total);

        // Convierte el carrito en un pedido. Todo pasa dentro de una transacción: si algo falla, no se guarda nada
        public async Task<int> ComprarAsync(Persona quien, CheckoutRequest datos, string urlApi)
        {
            // Cada persona solo puede comprar con su propio carrito
            if (datos.UserId != quien.Id) throw ReglaDeNegocioException.SinPermiso();
            var usuario = await _usuarios.ObtenerAsync(datos.UserId) ?? throw new ReglaDeNegocioException("Usuario no encontrado.");
            var (correo, nombre) = (usuario.Email, usuario.FirstName);

            var (pedido, compra, envio, cliente) = await _trabajo.EnTransaccionAsync(async () =>
            {
                var compra = await PrepararAsync(datos.UserId, datos.CouponCode);
                await ReservarAsync(compra);

                var pedido = CrearPedido(datos, compra);
                _pedidos.Agregar(pedido);
                await _trabajo.GuardarAsync(); // Con esto el pedido ya tiene número

                var (envio, factura, cliente) = CopiarDatosDeEntrega(datos, pedido.Id);
                _pedidos.Agregar(envio, factura, cliente);
                await _carrito.VaciarAsync(datos.UserId);
                await _trabajo.GuardarAsync();

                // El cobro va al final: si PayPal lo rechaza, se devuelve el stock y el pedido no queda guardado
                if (datos.PaymentMethod == "PayPal" && !string.IsNullOrEmpty(datos.PayPalOrderId))
                {
                    pedido.PaymentReference = await _paypal.CobrarAsync(datos.PayPalOrderId, compra.Cuentas.Total);
                    await _trabajo.GuardarAsync();
                }
                return (pedido, compra, envio, cliente);
            });

            var lineas = compra.Lineas.Select(l => new LineaDeCompra(l.Producto.Name, l.Producto.ImageUrl, l.Precio, l.Cantidad));
            await _correo.SendEmailAsync(correo, $"Confirmación de compra #{pedido.Id}",
                PlantillasCorreo.Compra(nombre, pedido.Id, HoraEcuador.Desde(pedido.CreatedAt), lineas, compra.Cuentas, envio, cliente, urlApi));
            return pedido.Id;
        }

        // Una línea del carrito con su producto y su precio ya con descuento
        private record Linea(Product Producto, int Cantidad, decimal Precio);
        private record Compra(List<Linea> Lineas, Desglose Cuentas, Coupon? Cupon);

        // Lee el carrito, comprueba el stock y el cupón, y hace las cuentas
        private async Task<Compra> PrepararAsync(int userId, string? codigoCupon)
        {
            var carrito = await _carrito.ConProductosAsync(userId);
            if (carrito.Count == 0) throw new ReglaDeNegocioException("Tu carrito está vacío.");

            var ajustes = await _ajustes.ObtenerAsync() ?? new Setting();
            var extras = (await _ajustes.ImpuestosAsync()).Where(e => e.IsActive);

            var lineas = new List<Linea>();
            foreach (var (producto, cantidad) in carrito)
            {
                if (cantidad < 1) throw new ReglaDeNegocioException($"La cantidad de {producto.Name} no es válida.");
                if (producto.Stock < cantidad) throw SinStock(producto);
                lineas.Add(new Linea(producto, cantidad, CalculadoraPedido.PrecioFinal(producto, ajustes.GlobalDiscountPercent)));
            }

            Coupon? cupon = null;
            if (!string.IsNullOrWhiteSpace(codigoCupon))
            {
                cupon = await _cupones.PorCodigoAsync(codigoCupon.Trim().ToUpperInvariant());
                var motivo = CalculadoraPedido.MotivoCuponInvalido(cupon, lineas.Sum(l => l.Precio * l.Cantidad), DateTime.UtcNow);
                if (motivo != null) throw new ReglaDeNegocioException(motivo);
            }

            return new Compra(lineas, CalculadoraPedido.Calcular(lineas.Select(l => (l.Precio, l.Cantidad)), ajustes, extras, cupon), cupon);
        }

        // Descuenta el stock y cuenta el uso del cupón.
        // Si dos personas compran la última unidad a la vez, solo una lo consigue
        private async Task ReservarAsync(Compra compra)
        {
            foreach (var linea in compra.Lineas)
                if (!await _productos.ReservarStockAsync(linea.Producto.Id, linea.Cantidad)) throw SinStock(linea.Producto);

            if (compra.Cupon != null && !await _cupones.UsarAsync(compra.Cupon.Id))
                throw new ReglaDeNegocioException("Ese cupón ya se usó el máximo de veces.");
        }

        private static ReglaDeNegocioException SinStock(Product producto) => new($"No hay suficiente stock de {producto.Name}.");

        // Arma el pedido con los datos de la compra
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
        private static (OrderShipping?, OrderBilling?, OrderClient?) CopiarDatosDeEntrega(CheckoutRequest datos, int pedidoId) => (
            datos.Shipping is { } s ? new OrderShipping { OrderId = pedidoId, FirstName = s.FirstName, LastName = s.LastName, Country = s.Country, Province = s.Province, City = s.City, PostalCode = s.PostalCode, AddressLine = s.AddressLine } : null,
            datos.Billing is { } b ? new OrderBilling { OrderId = pedidoId, Country = b.Country, Region = b.Region, City = b.City, AddressLine1 = b.AddressLine1, AddressLine2 = b.AddressLine2 ?? "" } : null,
            datos.Client is { } c ? new OrderClient { OrderId = pedidoId, FirstName = c.FirstName, LastName = c.LastName, CompanyName = c.CompanyName ?? "", Phone = c.Phone, Email = c.Email, Identification = c.Identification, OrderNotes = c.OrderNotes ?? "" } : null);

        // CONSULTAR ---------------------------------------

        public async Task<List<Order>> TodosAsync() => EnHoraDeEcuador(await _pedidos.ListarAsync());

        // Pedidos de una persona
        public async Task<List<PedidoCompletoDto>> DeUsuarioAsync(int userId)
        {
            var pedidos = EnHoraDeEcuador(await _pedidos.ListarAsync(userId));
            // Trae los datos de todos los pedidos juntos, en vez de hacer tres consultas por cada uno
            var entregas = await _pedidos.EntregasAsync(pedidos.Select(p => p.Id).ToList());
            return pedidos.Select(p => Completar(p, entregas)).ToList();
        }

        // Un pedido con sus datos de entrega
        public async Task<PedidoCompletoDto> VerAsync(Persona quien, int id)
        {
            var pedido = await ObtenerAsync(quien, id);
            EnHoraDeEcuador(new List<Order> { pedido });
            var completo = Completar(pedido, await _pedidos.EntregasAsync(new[] { id }));
            // En la demo, los datos de una persona real solo los ve ella misma
            if (!await _privacidad.PuedeVerAsync(quien, pedido.UserId))
            {
                PrivacidadDemo.Ocultar(completo.Shipping);
                PrivacidadDemo.Ocultar(completo.Billing);
                PrivacidadDemo.Ocultar(completo.Client);
            }
            return completo;
        }

        // Productos de un pedido
        public async Task<List<LineaDePedidoDto>> LineasAsync(Persona quien, int id)
        {
            await ObtenerAsync(quien, id);
            return await _pedidos.LineasAsync(id);
        }

        // Solo lo ve quien lo compró o el personal. A los demás se les responde como si no existiera
        private async Task<Order> ObtenerAsync(Persona quien, int id)
        {
            var pedido = await _pedidos.ObtenerAsync(id);
            if (pedido == null || (pedido.UserId != quien.Id && !quien.EsPersonal)) throw ReglaDeNegocioException.NoEncontrado("Pedido no encontrado.");
            return pedido;
        }

        // Une el pedido con sus datos de entrega
        private static PedidoCompletoDto Completar(Order pedido, EntregasDto entregas) => new(
            pedido,
            entregas.Shippings.FirstOrDefault(s => s.OrderId == pedido.Id),
            entregas.Billings.FirstOrDefault(b => b.OrderId == pedido.Id),
            entregas.Clients.FirstOrDefault(c => c.OrderId == pedido.Id));

        private static List<Order> EnHoraDeEcuador(List<Order> pedidos)
        {
            pedidos.ForEach(p => p.CreatedAt = HoraEcuador.Desde(p.CreatedAt));
            return pedidos;
        }

        // ENVIAR Y CANCELAR -------------------------------

        public async Task EnviarAsync(Persona quien, int id, string llegada)
        {
            var pedido = await RevisarCambioAsync(id, await _pedidos.MarcarEnviadoAsync(id, llegada));
            await _correo.SendEmailAsync(pedido.User.Email, $"Tu pedido #{id} fue enviado",
                PlantillasCorreo.PedidoEnviado(id, await TextoParaCorreoAsync(quien, llegada, pedido.UserId)));
        }

        // Cancela un pedido y devuelve sus productos al stock
        public async Task CancelarAsync(Persona quien, int id, string motivo)
        {
            var cambiado = await _trabajo.EnTransaccionAsync(async () =>
            {
                if (!await _pedidos.MarcarCanceladoAsync(id, motivo)) return false;
                foreach (var linea in await _pedidos.LineasAsync(id))
                    await _productos.DevolverStockAsync(linea.ProductId, linea.Quantity);
                return true;
            });

            var pedido = await RevisarCambioAsync(id, cambiado);
            await _correo.SendEmailAsync(pedido.User.Email, $"Tu pedido #{id} fue cancelado",
                PlantillasCorreo.PedidoCancelado(id, await TextoParaCorreoAsync(quien, motivo, pedido.UserId)));
        }

        // Si el pedido no cambió, explica por qué
        private async Task<Order> RevisarCambioAsync(int id, bool cambiado)
        {
            var pedido = await _pedidos.ObtenerConUsuarioAsync(id) ?? throw new ReglaDeNegocioException("Pedido no encontrado.");
            if (!cambiado) throw new ReglaDeNegocioException($"Este pedido ya está en estado \"{pedido.Status}\" y no se puede cambiar.");
            return pedido;
        }

        // En la demo cualquiera puede entrar como Supervisor, así que a una persona real no se le envían textos libres
        private async Task<string> TextoParaCorreoAsync(Persona quien, string texto, int userId) =>
            await _privacidad.PuedeVerAsync(quien, userId) ? texto : "puedes verlo en el detalle de tu pedido";
    }
}
