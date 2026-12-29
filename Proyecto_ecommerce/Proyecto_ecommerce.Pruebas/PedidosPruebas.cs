using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Dominio.Entidades;

namespace Proyecto_ecommerce.Pruebas
{
    // Pruebas de las compras y de los pedidos
    [Collection("Tienda")]
    public class PedidosPruebas
    {
        private readonly TiendaDePrueba _tienda;

        public PedidosPruebas(TiendaDePrueba tienda) => _tienda = tienda;

        private static Task<HttpResponseMessage> Agregar(HttpClient http, int userId, int productoId, int cantidad) =>
            http.PostAsync($"/api/cart?userId={userId}&productId={productoId}&qty={cantidad}", null);

        private static Task<HttpResponseMessage> Pagar(HttpClient http, int userId, string? cupon = null, string metodo = "Tarjeta") =>
            http.PostAsJsonAsync("/api/orders/checkout", new
            {
                userId, paymentMethod = metodo, couponCode = cupon, payPalOrderId = metodo == "PayPal" ? "ORDEN-1" : null,
                client = new { firstName = "Ana", lastName = "Prueba", companyName = "", phone = "0900000000", email = "ana@ejemplo.com", identification = "0000000000", orderNotes = "" },
                shipping = new { country = "Ecuador", province = "Guayas", city = "Milagro", postalCode = "091701", addressLine = "Calle 1" },
                billing = new { country = "Ecuador", region = "Guayas", city = "Milagro", addressLine1 = "Calle 1", addressLine2 = "" },
            });

        private static async Task<int> NumeroDePedido(HttpResponseMessage respuesta)
        {
            Assert.True(respuesta.IsSuccessStatusCode, await respuesta.Content.ReadAsStringAsync());
            return (await respuesta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("orderId").GetInt32();
        }

        private Task<int> Stock(int productoId) => _tienda.Consultar(db => db.Products.Where(p => p.Id == productoId).Select(p => p.Stock).FirstAsync());

        [Fact]
        public async Task Comprar_descuenta_el_stock_vacia_el_carrito_y_envia_el_correo()
        {
            var producto = await _tienda.NuevoProducto(10, 5);
            var (http, id, correo) = await _tienda.NuevoCliente();
            (await Agregar(http, id, producto.Id, 2)).EnsureSuccessStatusCode();

            var numero = await NumeroDePedido(await Pagar(http, id));

            Assert.Equal(3, await Stock(producto.Id));
            Assert.False(await _tienda.Consultar(db => db.CartItems.AnyAsync(c => c.UserId == id)));
            Assert.Contains(_tienda.Correo.Enviados, c => c.Para == correo && c.Asunto.Contains($"#{numero}"));
        }

        [Fact]
        public async Task El_pedido_conserva_su_desglose_aunque_cambie_el_iva()
        {
            var producto = await _tienda.NuevoProducto(100, 5);
            var (http, id, _) = await _tienda.NuevoCliente();
            await Agregar(http, id, producto.Id, 1);
            var numero = await NumeroDePedido(await Pagar(http, id));

            var admin = await _tienda.EntrarComo("admin");
            (await admin.PutAsJsonAsync("/api/settings", new { taxRate = 50, shippingCost = 99, globalDiscountPercent = 0 })).EnsureSuccessStatusCode();
            try
            {
                var pedido = (await http.GetFromJsonAsync<JsonElement>($"/api/orders/{numero}")).GetProperty("order");
                Assert.Equal(15m, pedido.GetProperty("taxRate").GetDecimal());
                Assert.Equal(15m, pedido.GetProperty("taxAmount").GetDecimal());
                Assert.Equal(3.50m, pedido.GetProperty("shippingCost").GetDecimal());
                Assert.Equal(118.50m, pedido.GetProperty("totalAmount").GetDecimal());
            }
            finally
            {
                await admin.PutAsJsonAsync("/api/settings", new { taxRate = 15, shippingCost = 3.5, globalDiscountPercent = 0 });
            }
        }

        [Fact]
        public async Task Cancelar_devuelve_el_stock_una_sola_vez()
        {
            var producto = await _tienda.NuevoProducto(10, 5);
            var (http, id, _) = await _tienda.NuevoCliente();
            await Agregar(http, id, producto.Id, 2);
            var numero = await NumeroDePedido(await Pagar(http, id));
            var supervisor = await _tienda.EntrarComo("supervisor");

            var primera = await supervisor.PostAsJsonAsync($"/api/orders/cancel?orderId={numero}", new { cancelReason = "Prueba" });
            var segunda = await supervisor.PostAsJsonAsync($"/api/orders/cancel?orderId={numero}", new { cancelReason = "Prueba" });

            Assert.Equal(HttpStatusCode.OK, primera.StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest, segunda.StatusCode);
            Assert.Equal(5, await Stock(producto.Id));
        }

        [Fact]
        public async Task Dos_personas_no_pueden_comprar_la_ultima_unidad()
        {
            var producto = await _tienda.NuevoProducto(10, 1);
            var (ana, idAna, _) = await _tienda.NuevoCliente();
            var (luis, idLuis, _) = await _tienda.NuevoCliente();
            await Agregar(ana, idAna, producto.Id, 1);
            await Agregar(luis, idLuis, producto.Id, 1);

            // Las dos compras salen al mismo tiempo
            var respuestas = await Task.WhenAll(Pagar(ana, idAna), Pagar(luis, idLuis));

            Assert.Single(respuestas, r => r.StatusCode == HttpStatusCode.OK);
            Assert.Single(respuestas, r => r.StatusCode == HttpStatusCode.BadRequest);
            Assert.Equal(0, await Stock(producto.Id));
        }

        [Fact]
        public async Task Si_PayPal_rechaza_el_cobro_no_se_guarda_nada()
        {
            var producto = await _tienda.NuevoProducto(10, 5);
            var (http, id, _) = await _tienda.NuevoCliente();
            await Agregar(http, id, producto.Id, 1);

            _tienda.PayPal.Rechazar = true;
            var rechazado = await Pagar(http, id, metodo: "PayPal");
            _tienda.PayPal.Rechazar = false;

            Assert.Equal(HttpStatusCode.BadRequest, rechazado.StatusCode);
            Assert.Equal(5, await Stock(producto.Id));
            Assert.False(await _tienda.Consultar(db => db.Orders.AnyAsync(o => o.UserId == id)));

            // El carrito sigue ahí, así que se puede volver a intentar
            var numero = await NumeroDePedido(await Pagar(http, id, metodo: "PayPal"));
            Assert.Equal("COBRO-1", await _tienda.Consultar(db => db.Orders.Where(o => o.Id == numero).Select(o => o.PaymentReference).FirstAsync()));
        }

        [Fact]
        public async Task El_carrito_y_el_pedido_muestran_el_mismo_total_con_cupon()
        {
            var producto = await _tienda.NuevoProducto(33.33m, 5);
            var (http, id, _) = await _tienda.NuevoCliente();
            await Agregar(http, id, producto.Id, 3);

            var cotizado = (await http.GetFromJsonAsync<JsonElement>("/api/orders/quote?coupon=bienvenida10")).GetProperty("total").GetDecimal();
            var numero = await NumeroDePedido(await Pagar(http, id, "BIENVENIDA10"));

            var pedido = await _tienda.Consultar(db => db.Orders.FirstAsync(o => o.Id == numero));
            Assert.Equal(cotizado, pedido.TotalAmount);
            Assert.Equal("BIENVENIDA10", pedido.CouponCode);
            Assert.Equal(10m, pedido.DiscountAmount); // 10 % de 99.99, redondeado
        }

        [Fact]
        public async Task Un_cupon_de_un_solo_uso_no_se_repite()
        {
            var codigo = $"UNICO{Random.Shared.Next(100000, 999999)}";
            await _tienda.Consultar(async db => { db.Coupons.Add(new Coupon { Code = codigo, DiscountPercent = 10, MaxUses = 1 }); return await db.SaveChangesAsync(); });
            var producto = await _tienda.NuevoProducto(10, 5);
            var (http, id, _) = await _tienda.NuevoCliente();

            await Agregar(http, id, producto.Id, 1);
            await NumeroDePedido(await Pagar(http, id, codigo));
            await Agregar(http, id, producto.Id, 1);

            Assert.Equal(HttpStatusCode.BadRequest, (await Pagar(http, id, codigo)).StatusCode);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-3)]
        [InlineData(6)] // Solo hay 5
        public async Task El_carrito_rechaza_cantidades_imposibles(int cantidad)
        {
            var producto = await _tienda.NuevoProducto(10, 5);
            var (http, id, _) = await _tienda.NuevoCliente();
            Assert.Equal(HttpStatusCode.BadRequest, (await Agregar(http, id, producto.Id, cantidad)).StatusCode);
        }

        [Fact]
        public async Task Nadie_ve_los_pedidos_de_otra_persona()
        {
            var producto = await _tienda.NuevoProducto(10, 5);
            var (ana, idAna, _) = await _tienda.NuevoCliente();
            await Agregar(ana, idAna, producto.Id, 1);
            var numero = await NumeroDePedido(await Pagar(ana, idAna));
            var (luis, _, _) = await _tienda.NuevoCliente();

            Assert.Equal(HttpStatusCode.NotFound, (await luis.GetAsync($"/api/orders/{numero}")).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await luis.GetAsync($"/api/orders/myorders?userId={idAna}")).StatusCode);
        }
    }
}
