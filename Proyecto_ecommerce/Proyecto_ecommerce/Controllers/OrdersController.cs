using Aplicacion.Dtos;
using Aplicacion.Puertos.Entrada;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Proyecto_ecommerce.Controllers
{
    // Pedidos: comprar, ver, enviar y cancelar
    [Authorize]
    public class OrdersController : ControladorBase
    {
        private readonly IPedidos _pedidos;

        public OrdersController(IPedidos pedidos) => _pedidos = pedidos;

        // GET: api/orders
        [HttpGet]
        [Authorize(Roles = "Admin,Supervisor")]
        public async Task<IActionResult> GetAllOrders() => Ok(await _pedidos.TodosAsync());

        // GET: api/orders/myorders?userId=123
        [HttpGet("myorders")]
        public async Task<IActionResult> GetMyOrders(int userId) => Ok(await _pedidos.DeUsuarioAsync(userId));

        // GET: api/orders/5
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetOrderById(int id) => Ok(await _pedidos.VerAsync(Quien, id));

        // GET: api/orders/5/items
        [HttpGet("{id:int}/items")]
        public async Task<IActionResult> GetOrderItems(int id) => Ok(await _pedidos.LineasAsync(Quien, id));

        // GET: api/orders/quote?coupon=BIENVENIDA10
        // Calcula el carrito de quien pregunta
        [HttpGet("quote")]
        public async Task<IActionResult> Quote(string? coupon) => Ok(await _pedidos.CotizarAsync(Quien.Id, coupon));

        // POST: api/orders/checkout
        [HttpPost("checkout")]
        public async Task<IActionResult> Checkout([FromBody] CheckoutRequest datos)
        {
            var numero = await _pedidos.ComprarAsync(Quien, datos, $"{Request.Scheme}://{Request.Host}");
            return Ok(new { message = "Compra procesada.", orderId = numero });
        }

        // POST: api/orders/send?orderId=5
        [HttpPost("send")]
        [Authorize(Roles = "Admin,Supervisor")]
        public async Task<IActionResult> SendOrder(int orderId, [FromBody] SendOrderRequest datos)
        {
            await _pedidos.EnviarAsync(Quien, orderId, datos.EstimatedTime);
            return Ok("Pedido enviado.");
        }

        // POST: api/orders/cancel?orderId=5
        [HttpPost("cancel")]
        [Authorize(Roles = "Admin,Supervisor")]
        public async Task<IActionResult> CancelOrder(int orderId, [FromBody] CancelOrderRequest datos)
        {
            await _pedidos.CancelarAsync(Quien, orderId, datos.CancelReason);
            return Ok("Pedido cancelado. Los productos volvieron al stock.");
        }
    }
}
