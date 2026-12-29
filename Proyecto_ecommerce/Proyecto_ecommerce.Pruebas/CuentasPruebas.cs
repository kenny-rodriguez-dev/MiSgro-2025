using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Dominio.Entidades;
using Infraestructura.Datos;

namespace Proyecto_ecommerce.Pruebas
{
    // Pruebas de las cuentas y de las opiniones
    [Collection("Tienda")]
    public class CuentasPruebas
    {
        private readonly TiendaDePrueba _tienda;

        public CuentasPruebas(TiendaDePrueba tienda) => _tienda = tienda;

        [Fact]
        public async Task El_registro_pide_confirmar_el_correo()
        {
            var http = _tienda.CreateClient();
            var correo = $"{Guid.NewGuid():N}@ejemplo.com";
            var login = new { email = correo, password = TiendaDePrueba.Clave };

            // Aunque se envíe un rol, la cuenta se crea como cliente
            var registro = await http.PostAsJsonAsync("/api/auth/register", new { firstName = "Ana", lastName = "Prueba", email = correo, password = TiendaDePrueba.Clave, role = "Admin" });
            Assert.True(registro.IsSuccessStatusCode, await registro.Content.ReadAsStringAsync());
            Assert.Equal(HttpStatusCode.Forbidden, (await http.PostAsJsonAsync("/api/auth/login", login)).StatusCode);

            var codigo = Regex.Match(_tienda.Correo.Enviados.Last(c => c.Para == correo).Contenido, @">(\d{6})<").Groups[1].Value;
            var equivocado = codigo == "111111" ? "222222" : "111111";
            Assert.Equal(HttpStatusCode.BadRequest, (await http.PostAsJsonAsync("/api/auth/confirmemail", new { email = correo, code = equivocado })).StatusCode);
            (await http.PostAsJsonAsync("/api/auth/confirmemail", new { email = correo, code = codigo })).EnsureSuccessStatusCode();

            var sesion = await (await http.PostAsJsonAsync("/api/auth/login", login)).Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal("User", sesion.GetProperty("userData").GetProperty("role").GetString());
        }

        [Fact]
        public async Task Eliminar_la_cuenta_borra_los_datos_y_cierra_la_sesion()
        {
            var producto = await _tienda.NuevoProducto(10, 5);
            var (http, id, correo) = await _tienda.NuevoCliente();
            var pedido = await _tienda.Consultar(async db =>
            {
                var nuevo = new Order { UserId = id, Status = EstadoPedido.Enviado, TotalAmount = 10, OrderItems = { new OrderItem { ProductId = producto.Id, Quantity = 1, Price = 10 } } };
                db.Orders.Add(nuevo);
                await db.SaveChangesAsync();
                db.OrderClients.Add(new OrderClient { OrderId = nuevo.Id, FirstName = "Ana", Phone = "0900000000" });
                await db.SaveChangesAsync();
                return nuevo.Id;
            });

            HttpRequestMessage Eliminar(string escrito) => new(HttpMethod.Delete, "/api/myaccount") { Content = JsonContent.Create(new { confirmEmail = escrito }) };
            Assert.Equal(HttpStatusCode.BadRequest, (await http.SendAsync(Eliminar("otro@ejemplo.com"))).StatusCode);
            (await http.SendAsync(Eliminar(correo))).EnsureSuccessStatusCode();

            Assert.Equal(HttpStatusCode.Unauthorized, (await http.GetAsync("/api/myaccount/profile")).StatusCode);
            Assert.False(await _tienda.Consultar(db => db.Users.AnyAsync(u => u.Email == correo)));
            Assert.False(await _tienda.Consultar(db => db.OrderClients.AnyAsync(c => c.OrderId == pedido)));
            Assert.True(await _tienda.Consultar(db => db.Orders.AnyAsync(o => o.Id == pedido)));
        }

        [Fact]
        public async Task Las_cuentas_de_prueba_no_se_pueden_eliminar()
        {
            var http = await _tienda.EntrarComo("cliente");
            var respuesta = await http.SendAsync(new HttpRequestMessage(HttpMethod.Delete, "/api/myaccount") { Content = JsonContent.Create(new { confirmEmail = "cliente@misgro.test" }) });
            Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        }

        [Fact]
        public async Task Un_supervisor_no_puede_cambiar_roles()
        {
            var (_, id, _) = await _tienda.NuevoCliente();
            var supervisor = await _tienda.EntrarComo("supervisor");
            Assert.Equal(HttpStatusCode.Forbidden, (await supervisor.PatchAsJsonAsync($"/api/users/{id}/role", new { newRole = "Admin" })).StatusCode);
        }

        [Fact]
        public async Task Solo_opina_quien_compro_y_una_sola_vez()
        {
            var producto = await _tienda.NuevoProducto(10, 5);
            var (http, id, _) = await _tienda.NuevoCliente();
            MultipartFormDataContent Opinion() => new() { { new StringContent("5"), "rating" }, { new StringContent("Muy bueno"), "comment" } };
            var ruta = $"/api/reviews/product/{producto.Id}";

            Assert.Equal(HttpStatusCode.BadRequest, (await http.PostAsync(ruta, Opinion())).StatusCode);

            await _tienda.Consultar(async db =>
            {
                db.Orders.Add(new Order { UserId = id, OrderItems = { new OrderItem { ProductId = producto.Id, Quantity = 1, Price = 10 } } });
                return await db.SaveChangesAsync();
            });
            Assert.True((await http.GetFromJsonAsync<JsonElement>(ruta)).GetProperty("canReview").GetBoolean());
            Assert.Equal(HttpStatusCode.OK, (await http.PostAsync(ruta, Opinion())).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest, (await http.PostAsync(ruta, Opinion())).StatusCode);

            var opiniones = (await http.GetFromJsonAsync<JsonElement>(ruta)).GetProperty("reviews");
            Assert.Equal("Ana P.", opiniones[0].GetProperty("author").GetString());
        }

        [Fact]
        public async Task Una_base_antigua_se_actualiza_sin_perder_datos()
        {
            var opciones = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(TiendaDePrueba.Conexion($"MiSgro_Antigua_{Guid.NewGuid():N}")).Options;
            await using var db = new AppDbContext(opciones);
            await db.Database.EnsureCreatedAsync();
            try
            {
                // Deja la base como estaba en la versión anterior, con un cliente y un pedido
                await db.Database.ExecuteSqlRawAsync(@"
                    DROP TABLE Reviews; DROP TABLE Coupons;
                    ALTER TABLE Orders DROP COLUMN Subtotal, DiscountAmount, TaxRate, TaxAmount, ExtraTaxTotal, ExtraTaxesDetail, ShippingCost, CouponCode, PaymentMethod, PaymentReference;
                    ALTER TABLE Users DROP COLUMN EmailConfirmed, ConfirmationCodeHash, ConfirmationExpiresAt, ConfirmationAttempts, DeletedAt;");
                await db.Database.ExecuteSqlRawAsync(@"
                    INSERT INTO Settings (TaxRate, ShippingCost, GlobalDiscountPercent) VALUES (15, 3.5, 0);
                    INSERT INTO Products (Name, Description, Price, ImageUrl, Stock, CreatedAt, DiscountPercent, IsDiscountActive) VALUES ('Taza', '', 10, '', 5, GETUTCDATE(), 0, 0);
                    INSERT INTO Users (FirstName, LastName, Email, PasswordHash, Role, CreatedAt, UpdatedAt) VALUES ('Ana', 'Antigua', 'ana@ejemplo.com', 'x', 'User', GETUTCDATE(), GETUTCDATE());
                    INSERT INTO Orders (UserId, TotalAmount, CreatedAt, Status) VALUES (1, 15.00, GETUTCDATE(), 'Enviado');
                    INSERT INTO OrderItems (OrderId, ProductId, Quantity, Price) VALUES (1, 1, 1, 10);");

                // Se ejecuta dos veces para comprobar que repetirla no causa errores
                await ActualizacionBase.AplicarAsync(db);
                await ActualizacionBase.AplicarAsync(db);

                Assert.True((await db.Users.SingleAsync()).EmailConfirmed);
                var pedido = await db.Orders.SingleAsync();
                Assert.Equal(10m, pedido.Subtotal);
                Assert.Equal(1.50m, pedido.TaxAmount);
                Assert.Empty(await db.Coupons.ToListAsync());
                Assert.Empty(await db.Reviews.ToListAsync());
            }
            finally
            {
                await db.Database.EnsureDeletedAsync();
            }
        }
    }
}
