using Microsoft.EntityFrameworkCore;
using Dominio.Entidades;
using Dominio.Reglas;

namespace Infraestructura.Datos
{
    // Datos de ejemplo para que cualquiera pueda probar la tienda sin cargar nada a mano.
    // Se puede ejecutar muchas veces: solo agrega lo que falta y nunca duplica.
    public static class DatosDePrueba
    {
        // Contraseña de las tres cuentas de prueba. Es pública a propósito: está en el README
        public const string Clave = "Demo2026!";

        // Forma de cada producto de la lista de abajo
        private record Ficha(string Imagen, string Nombre, string Categoria, decimal Precio, int Stock, decimal Descuento, string Resumen, string Descripcion);

        // Forma de cada pedido de ejemplo: hace cuántos días se hizo, en qué estado está y qué lleva (producto y cantidad)
        private record PedidoDeEjemplo(string Correo, int HaceDias, string Estado, (string Producto, int Cantidad)[] Lineas);

        // Cuentas para entrar a la tienda, una por cada rol
        private static readonly (string Nombre, string Apellido, string Correo, string Rol)[] Cuentas =
        {
            ("Cliente", "Demo", "cliente" + CuentasDePrueba.Dominio, "User"),
            ("Supervisor", "Demo", "supervisor" + CuentasDePrueba.Dominio, "Supervisor"),
            ("Admin", "Demo", "admin" + CuentasDePrueba.Dominio, "Admin"),
        };

        // Categorías del catálogo
        private static readonly string[] Categorias = { "Tecnología", "Hogar", "Deportes", "Moda", "Papelería" };

        // Productos del catálogo: imagen, nombre, categoría, precio, stock, descuento (%), resumen y descripción
        private static readonly Ficha[] Productos =
        {
            new("audifonos", "Audífonos inalámbricos Aura", "Tecnología", 49.90m, 35, 15, "Sonido claro y hasta 30 horas de batería.",
                "<p>Audífonos de diadema con almohadillas suaves y conexión Bluetooth.</p><ul><li>Hasta 30 horas de batería</li><li>Micrófono integrado</li><li>Se pliegan para guardarlos</li></ul>"),
            new("teclado", "Teclado mecánico compacto K65", "Tecnología", 62.50m, 20, 0, "Teclas mecánicas en un formato pequeño.",
                "<p>Teclado compacto que deja más espacio libre en el escritorio.</p><ul><li>Interruptores mecánicos</li><li>Cable USB-C desmontable</li><li>Distribución en español</li></ul>"),
            new("mouse", "Mouse inalámbrico Lite", "Tecnología", 18.75m, 60, 0, "Ligero, silencioso y con pila de larga duración.",
                "<p>Mouse de tamaño medio para mano derecha o izquierda.</p><ul><li>Clic silencioso</li><li>Tres niveles de sensibilidad</li><li>Receptor USB incluido</li></ul>"),
            new("parlante", "Parlante Bluetooth Eco", "Tecnología", 34.99m, 28, 10, "Portátil y resistente a salpicaduras.",
                "<p>Parlante cilíndrico para llevar a cualquier parte.</p><ul><li>12 horas de música</li><li>Resistente a salpicaduras</li><li>Se puede enlazar con otro igual</li></ul>"),
            new("smartwatch", "Reloj inteligente Pulso", "Tecnología", 79.00m, 15, 20, "Mide pasos, sueño y ritmo cardíaco.",
                "<p>Reloj con pantalla a color y correa intercambiable.</p><ul><li>Hasta 7 días de batería</li><li>Notificaciones del celular</li><li>Resistente al agua</li></ul>"),
            new("lampara", "Lámpara de escritorio LED", "Hogar", 27.40m, 40, 0, "Brazo ajustable y tres tonos de luz.",
                "<p>Ilumina tu espacio de trabajo sin cansar la vista.</p><ul><li>Tres tonos de luz</li><li>Brazo articulado</li><li>Bajo consumo</li></ul>"),
            new("taza", "Taza de cerámica 350 ml", "Hogar", 8.50m, 80, 0, "Apta para microondas y lavavajillas.",
                "<p>Taza esmaltada para café, té o chocolate.</p><ul><li>Capacidad de 350 ml</li><li>Apta para microondas</li></ul>"),
            new("maceta", "Planta decorativa con maceta", "Hogar", 16.90m, 25, 0, "Verde todo el año y sin necesidad de riego.",
                "<p>Planta artificial con maceta de cerámica, lista para decorar.</p><ul><li>Altura aproximada de 35 cm</li><li>No necesita riego</li></ul>"),
            new("reloj-pared", "Reloj de pared minimalista", "Hogar", 21.00m, 18, 10, "Movimiento silencioso, 30 cm de diámetro.",
                "<p>Reloj de lectura fácil para sala, cocina u oficina.</p><ul><li>30 cm de diámetro</li><li>Movimiento silencioso</li><li>Funciona con una pila AA</li></ul>"),
            new("balon", "Balón de básquet N.º 7", "Deportes", 24.99m, 30, 0, "Buen agarre para cancha interior o exterior.",
                "<p>Balón de tamaño oficial con superficie texturizada.</p><ul><li>Tamaño 7</li><li>Para interior y exterior</li></ul>"),
            new("mancuernas", "Par de mancuernas de 5 kg", "Deportes", 32.00m, 22, 0, "Recubiertas para cuidar el piso y las manos.",
                "<p>Par de mancuernas para entrenar en casa.</p><ul><li>Dos piezas de 5 kg</li><li>Agarre antideslizante</li></ul>"),
            new("botella", "Botella térmica 750 ml", "Deportes", 19.95m, 55, 15, "Mantiene el frío 24 horas y el calor 12.",
                "<p>Botella de acero inoxidable de doble pared.</p><ul><li>Capacidad de 750 ml</li><li>Tapa hermética</li></ul>"),
            new("mochila", "Mochila urbana 20 L", "Moda", 42.00m, 24, 0, "Compartimiento acolchado para laptop.",
                "<p>Mochila para el trabajo, la universidad o un viaje corto.</p><ul><li>Espacio para laptop de 15 pulgadas</li><li>Tela repelente al agua</li></ul>"),
            new("gorra", "Gorra clásica ajustable", "Moda", 12.90m, 50, 0, "Algodón con cierre ajustable.",
                "<p>Gorra de visera curva que combina con todo.</p><ul><li>100 % algodón</li><li>Talla única ajustable</li></ul>"),
            new("camiseta", "Camiseta básica de algodón", "Moda", 14.50m, 70, 0, "Suave, fresca y de corte recto.",
                "<p>Camiseta de algodón peinado para todos los días.</p><ul><li>Tallas S a XL</li><li>Corte recto</li></ul>"),
            new("gafas", "Gafas de sol Costa", "Moda", 22.75m, 0, 0, "Lentes con protección UV400.",
                "<p>Gafas livianas con lentes oscuros.</p><ul><li>Protección UV400</li><li>Incluye estuche</li></ul>"),
            new("cuaderno", "Cuaderno de notas A5", "Papelería", 6.80m, 90, 0, "160 páginas punteadas y tapa dura.",
                "<p>Cuaderno para apuntes, listas o bocetos.</p><ul><li>160 páginas punteadas</li><li>Cinta separadora y elástico</li></ul>"),
            new("lapices", "Set de 6 lápices de colores", "Papelería", 5.25m, 100, 0, "Colores intensos y mina resistente.",
                "<p>Lápices de madera para dibujar y colorear.</p><ul><li>6 colores</li><li>Mina resistente</li></ul>"),
        };

        // Pedidos de ejemplo, para que las pantallas de pedidos y métricas no salgan vacías
        private static readonly PedidoDeEjemplo[] Pedidos =
        {
            new("cliente@misgro.test", 58, "Enviado", new[] { ("Mochila urbana 20 L", 1), ("Cuaderno de notas A5", 3) }),
            new("cliente@misgro.test", 41, "Enviado", new[] { ("Audífonos inalámbricos Aura", 1) }),
            new("cliente@misgro.test", 33, "Cancelado", new[] { ("Balón de básquet N.º 7", 1) }),
            new("cliente@misgro.test", 24, "Enviado", new[] { ("Teclado mecánico compacto K65", 1), ("Mouse inalámbrico Lite", 1) }),
            new("cliente@misgro.test", 17, "Enviado", new[] { ("Par de mancuernas de 5 kg", 1), ("Botella térmica 750 ml", 2) }),
            new("cliente@misgro.test", 9, "Enviado", new[] { ("Lámpara de escritorio LED", 1), ("Taza de cerámica 350 ml", 2) }),
            new("cliente@misgro.test", 3, "Pendiente", new[] { ("Reloj inteligente Pulso", 1) }),
            new("cliente@misgro.test", 1, "Pendiente", new[] { ("Camiseta básica de algodón", 2), ("Gorra clásica ajustable", 1) }),
        };

        // Opiniones de ejemplo: producto, estrellas y comentario. Son de productos que compró la cuenta de prueba
        private static readonly (string Producto, int Estrellas, string Texto)[] Opiniones =
        {
            ("Audífonos inalámbricos Aura", 5, "Opinión de ejemplo: se escuchan bien y la batería dura bastante."),
            ("Mochila urbana 20 L", 4, "Opinión de ejemplo: cómoda y entra la laptop sin problema."),
            ("Lámpara de escritorio LED", 5, "Opinión de ejemplo: la luz cálida es muy buena para leer de noche."),
        };

        // Punto de entrada: siembra cada parte en orden, porque los pedidos necesitan que ya existan usuarios y productos
        public static async Task SembrarAsync(AppDbContext db, CancellationToken cancelar = default)
        {
            await SembrarAjustesAsync(db, cancelar);
            await SembrarCuentasAsync(db, cancelar);
            await SembrarCatalogoAsync(db, cancelar);
            await SembrarDatosDelClienteAsync(db, cancelar);
            await SembrarCuponesAsync(db, cancelar);
            await SembrarOpinionesAsync(db, cancelar);
        }

        // Dos cupones para probar el carrito. Si alguien los cambió o los borró, vuelven a su estado original
        private static async Task SembrarCuponesAsync(AppDbContext db, CancellationToken cancelar)
        {
            foreach (var (codigo, porcentaje, minimo) in new[] { ("BIENVENIDA10", 10m, 0m), ("AHORRA20", 20m, 100m) })
            {
                var cupon = await db.Coupons.FirstOrDefaultAsync(c => c.Code == codigo, cancelar);
                if (cupon == null)
                {
                    cupon = new Coupon { Code = codigo };
                    db.Coupons.Add(cupon);
                }
                cupon.DiscountPercent = porcentaje;
                cupon.MinSubtotal = minimo;
                cupon.MaxUses = null;
                cupon.ExpiresAt = null;
                cupon.IsActive = true;
            }
            await db.SaveChangesAsync(cancelar);
        }

        // Opiniones de ejemplo de la cuenta de cliente. Lo que otros escriban con esa cuenta se borra en cada arranque
        private static async Task SembrarOpinionesAsync(AppDbContext db, CancellationToken cancelar)
        {
            var cliente = await db.Users.FirstAsync(u => u.Email == "cliente" + CuentasDePrueba.Dominio, cancelar);
            var productos = await db.Products.ToListAsync(cancelar);
            var actuales = await db.Reviews.Where(r => r.UserId == cliente.Id).ToListAsync(cancelar);
            db.Reviews.RemoveRange(actuales);
            await db.SaveChangesAsync(cancelar);

            foreach (var (nombre, estrellas, texto) in Opiniones)
            {
                var producto = productos.FirstOrDefault(p => p.Name == nombre);
                if (producto != null)
                    db.Reviews.Add(new Review { ProductId = producto.Id, UserId = cliente.Id, Rating = estrellas, Comment = texto, CreatedAt = DateTime.UtcNow.AddDays(-7) });
            }
            await db.SaveChangesAsync(cancelar);
        }

        // IVA, envío e impuesto extra
        private static async Task SembrarAjustesAsync(AppDbContext db, CancellationToken cancelar)
        {
            // Busca la configuración de la tienda (IVA y envío)
            var ajustes = await db.Settings.FirstOrDefaultAsync(cancelar);
            if (ajustes == null)
            {
                // Si no existe, la crea
                ajustes = new Setting();
                db.Settings.Add(ajustes);
            }
            // Solo cambia los valores si nadie los ha tocado todavía
            if (ajustes.TaxRate == 12 && ajustes.ShippingCost == 0 && ajustes.GlobalDiscountPercent == 0)
            {
                ajustes.TaxRate = 15;          // IVA de Ecuador
                ajustes.ShippingCost = 3.50m;  // Costo de envío de ejemplo
            }

            // Un impuesto extra apagado, para que el administrador vea cómo funciona esa pantalla
            if (!await db.ExtraTaxes.AnyAsync(cancelar))
                db.ExtraTaxes.Add(new ExtraTax { Name = "Embalaje ecológico", IsPercentage = false, Value = 1, IsActive = false });

            await db.SaveChangesAsync(cancelar);
        }

        // Cuentas de prueba
        private static async Task SembrarCuentasAsync(AppDbContext db, CancellationToken cancelar)
        {
            foreach (var (nombre, apellido, correo, rol) in Cuentas)
            {
                var usuario = await db.Users.FirstOrDefaultAsync(u => u.Email == correo, cancelar);
                if (usuario == null)
                {
                    // La cuenta no existe: la crea
                    usuario = new User { Email = correo, PasswordHash = "" };
                    db.Users.Add(usuario);
                }
                // Restaura el nombre y el rol en cada arranque, por si alguien los cambió
                usuario.FirstName = nombre;
                usuario.LastName = apellido;
                usuario.Role = rol;
                usuario.EmailConfirmed = true;
                // Vuelve a guardar la contraseña solo si no es la de prueba
                if (string.IsNullOrEmpty(usuario.PasswordHash) || !BCrypt.Net.BCrypt.Verify(Clave, usuario.PasswordHash))
                    usuario.PasswordHash = BCrypt.Net.BCrypt.HashPassword(Clave);
            }
            await db.SaveChangesAsync(cancelar);
        }

        // Categorías y productos
        private static async Task SembrarCatalogoAsync(AppDbContext db, CancellationToken cancelar)
        {
            // Agrega las categorías que falten
            var categorias = await db.Categories.ToListAsync(cancelar);
            foreach (var nombre in Categorias)
            {
                if (categorias.Any(c => c.Name == nombre)) continue;
                var nueva = new Category { Name = nombre };
                categorias.Add(nueva);
                db.Categories.Add(nueva);
            }
            await db.SaveChangesAsync(cancelar);

            // Agrega los productos que falten
            var existentes = await db.Products.ToListAsync(cancelar);
            foreach (var ficha in Productos)
            {
                var producto = existentes.FirstOrDefault(p => p.Name == ficha.Nombre);
                if (producto != null)
                {
                    // Ya existe: si se agotó por las compras de prueba, repone el stock
                    if (producto.Stock <= 0) producto.Stock = ficha.Stock;
                    continue;
                }
                producto = new Product
                {
                    Name = ficha.Nombre,
                    ShortDescription = ficha.Resumen,
                    Description = ficha.Descripcion,
                    Price = ficha.Precio,
                    Stock = ficha.Stock,
                    DiscountPercent = ficha.Descuento,
                    IsDiscountActive = ficha.Descuento > 0,
                    ImageUrl = $"/images/demo/{ficha.Imagen}.jpg",
                };
                db.Products.Add(producto);
                // Une el producto con su categoría
                db.ProductCategories.Add(new ProductCategory
                {
                    Product = producto,
                    Category = categorias.First(c => c.Name == ficha.Categoria),
                });
            }
            await db.SaveChangesAsync(cancelar);
        }

        // Dirección, favoritos y pedidos del cliente de prueba
        private static async Task SembrarDatosDelClienteAsync(AppDbContext db, CancellationToken cancelar)
        {
            // Todo lo de abajo pertenece a la cuenta de cliente de prueba
            var cliente = await db.Users.FirstAsync(u => u.Email == "cliente" + CuentasDePrueba.Dominio, cancelar);

            // Dirección de envío, para poder comprar sin llenar formularios
            if (!await db.ShippingAddresses.AnyAsync(a => a.UserId == cliente.Id, cancelar))
                db.ShippingAddresses.Add(new ShippingAddress { UserId = cliente.Id, Country = "Ecuador", Province = "Guayas", City = "Milagro", PostalCode = "091701", AddressLine = "Calle de Ejemplo 123" });

            // Datos de facturación
            if (!await db.BillingDetails.AnyAsync(b => b.UserId == cliente.Id, cancelar))
                db.BillingDetails.Add(new BillingDetail { UserId = cliente.Id, Country = "Ecuador", Region = "Guayas", City = "Milagro", AddressLine1 = "Calle de Ejemplo 123" });

            // Datos del cliente (inventados)
            if (!await db.ClientDatas.AnyAsync(c => c.UserId == cliente.Id, cancelar))
                db.ClientDatas.Add(new ClientData { UserId = cliente.Id, FirstName = "Cliente", LastName = "Demo", Phone = "0900000000", Email = cliente.Email, Identification = "0000000000" });

            // Método de pago de ejemplo: solo es un texto, la tienda no cobra de verdad
            if (!await db.PaymentMethods.AnyAsync(p => p.UserId == cliente.Id, cancelar))
                db.PaymentMethods.Add(new PaymentMethod { UserId = cliente.Id, Type = "Tarjeta", MaskedData = "**** **** **** 4242" });

            // Dos favoritos
            var productos = await db.Products.ToListAsync(cancelar);
            if (!await db.WishlistItems.AnyAsync(w => w.UserId == cliente.Id, cancelar))
            {
                foreach (var nombre in new[] { "Reloj inteligente Pulso", "Mochila urbana 20 L" })
                {
                    var favorito = productos.FirstOrDefault(p => p.Name == nombre);
                    if (favorito != null) db.WishlistItems.Add(new WishListItem { UserId = cliente.Id, ProductId = favorito.Id });
                }
            }
            await db.SaveChangesAsync(cancelar);

            // Si el cliente ya tiene pedidos, no agrega más
            if (await db.Orders.AnyAsync(o => o.UserId == cliente.Id, cancelar)) return;

            var ajustes = await db.Settings.FirstAsync(cancelar);
            foreach (var ejemplo in Pedidos)
            {
                // Calcula cada línea con el descuento del producto, igual que en una compra normal
                var lineas = new List<OrderItem>();
                foreach (var (nombre, cantidad) in ejemplo.Lineas)
                {
                    var producto = productos.FirstOrDefault(p => p.Name == nombre);
                    if (producto == null) continue;
                    lineas.Add(new OrderItem { ProductId = producto.Id, Quantity = cantidad, Price = CalculadoraPedido.PrecioFinal(producto, 0) });
                }
                if (lineas.Count == 0) continue;

                // Usa la misma calculadora que una compra real
                var cuentas = CalculadoraPedido.Calcular(lineas.Select(l => (l.Price, l.Quantity)), ajustes, Array.Empty<ExtraTax>());
                var pedido = new Order
                {
                    UserId = cliente.Id,
                    CreatedAt = DateTime.UtcNow.AddDays(-ejemplo.HaceDias),
                    Status = ejemplo.Estado,
                    Subtotal = cuentas.Subtotal,
                    DiscountAmount = 0,
                    TaxRate = cuentas.TasaIva,
                    TaxAmount = cuentas.Iva,
                    ExtraTaxTotal = 0,
                    ShippingCost = cuentas.Envio,
                    TotalAmount = cuentas.Total,
                    PaymentMethod = "Tarjeta",
                    ShippingEta = ejemplo.Estado == "Enviado" ? DateTime.UtcNow.AddDays(3 - ejemplo.HaceDias).ToString("yyyy-MM-dd") : null,
                    CancelReason = ejemplo.Estado == "Cancelado" ? "El cliente cambió de opinión" : null,
                    OrderItems = lineas,
                };
                db.Orders.Add(pedido);
                // Guarda el pedido para conocer su número, que necesitan los datos de abajo
                await db.SaveChangesAsync(cancelar);

                db.OrderShippings.Add(new OrderShipping { OrderId = pedido.Id, FirstName = "Cliente", LastName = "Demo", Country = "Ecuador", Province = "Guayas", City = "Milagro", PostalCode = "091701", AddressLine = "Calle de Ejemplo 123" });
                db.OrderBillings.Add(new OrderBilling { OrderId = pedido.Id, Country = "Ecuador", Region = "Guayas", City = "Milagro", AddressLine1 = "Calle de Ejemplo 123" });
                db.OrderClients.Add(new OrderClient { OrderId = pedido.Id, FirstName = "Cliente", LastName = "Demo", Phone = "0900000000", Email = cliente.Email, Identification = "0000000000" });
                await db.SaveChangesAsync(cancelar);
            }
        }
    }
}
