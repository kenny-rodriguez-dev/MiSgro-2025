using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Proyecto_ecommerce.Data;
using Proyecto_ecommerce.Dtos;
using Proyecto_ecommerce.Models;
using Proyecto_ecommerce.Services;

namespace Proyecto_ecommerce.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class OrdersController : ControllerBase
    {
        private readonly AppDbContext _db;
        private readonly PedidoService _pedidos;
        private readonly PrivacidadDemo _privacidad;
        private readonly IEmailService _correo;

        public OrdersController(AppDbContext db, PedidoService pedidos, PrivacidadDemo privacidad, IEmailService correo)
        {
            _db = db;
            _pedidos = pedidos;
            _privacidad = privacidad;
            _correo = correo;
        }

        // Número del usuario que inició sesión, guardado en su token
        private int UsuarioActual => int.Parse(User.FindFirst("userId")!.Value);

        // Dice si el pedido es de quien pregunta, o si quien pregunta es Admin o Supervisor
        private bool PuedeVer(Order pedido) =>
            User.IsInRole("Admin") || User.IsInRole("Supervisor") || UsuarioActual == pedido.UserId;

        // En la demo cualquiera puede entrar como Supervisor, así que a una persona real no se le envían textos libres
        private async Task<string> TextoParaCorreo(string texto, int userId) =>
            await _privacidad.PuedeVer(User, userId) ? texto : "puedes verlo en el detalle de tu pedido";

        // GET: api/orders
        [HttpGet]
        [Authorize(Roles = "Admin,Supervisor")]
        public async Task<IActionResult> GetAllOrders()
        {
            var pedidos = await _db.Orders.AsNoTracking().OrderByDescending(o => o.Id).ToListAsync();
            pedidos.ForEach(p => p.CreatedAt = HoraEcuador.Desde(p.CreatedAt));
            return Ok(pedidos);
        }

        // GET: api/orders/myorders?userId=123
        [HttpGet("myorders")]
        public async Task<IActionResult> GetMyOrders(int userId)
        {
            var pedidos = await _db.Orders.AsNoTracking().Where(o => o.UserId == userId).OrderByDescending(o => o.Id).ToListAsync();
            pedidos.ForEach(p => p.CreatedAt = HoraEcuador.Desde(p.CreatedAt));

            // Trae los datos de todos los pedidos juntos, en vez de hacer tres consultas por cada uno
            var ids = pedidos.Select(p => p.Id).ToList();
            var envios = await _db.OrderShippings.AsNoTracking().Where(s => ids.Contains(s.OrderId)).ToListAsync();
            var facturas = await _db.OrderBillings.AsNoTracking().Where(b => ids.Contains(b.OrderId)).ToListAsync();
            var clientes = await _db.OrderClients.AsNoTracking().Where(c => ids.Contains(c.OrderId)).ToListAsync();

            return Ok(pedidos.Select(order => new
            {
                order,
                shipping = envios.FirstOrDefault(s => s.OrderId == order.Id),
                billing = facturas.FirstOrDefault(b => b.OrderId == order.Id),
                client = clientes.FirstOrDefault(c => c.OrderId == order.Id),
            }));
        }

        // GET: api/orders/5
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetOrderById(int id)
        {
            var order = await _db.Orders.AsNoTracking().FirstOrDefaultAsync(o => o.Id == id);
            if (order == null || !PuedeVer(order)) return NotFound("Pedido no encontrado.");
            order.CreatedAt = HoraEcuador.Desde(order.CreatedAt);

            var shipping = await _db.OrderShippings.AsNoTracking().FirstOrDefaultAsync(s => s.OrderId == id);
            var billing = await _db.OrderBillings.AsNoTracking().FirstOrDefaultAsync(b => b.OrderId == id);
            var client = await _db.OrderClients.AsNoTracking().FirstOrDefaultAsync(c => c.OrderId == id);
            // En la demo, los datos de una persona real solo los ve ella misma
            if (!await _privacidad.PuedeVer(User, order.UserId))
            {
                PrivacidadDemo.Ocultar(shipping);
                PrivacidadDemo.Ocultar(billing);
                PrivacidadDemo.Ocultar(client);
            }
            return Ok(new { order, shipping, billing, client });
        }

        // GET: api/orders/5/items
        [HttpGet("{id:int}/items")]
        public async Task<IActionResult> GetOrderItems(int id)
        {
            var order = await _db.Orders.AsNoTracking().FirstOrDefaultAsync(o => o.Id == id);
            if (order == null || !PuedeVer(order)) return NotFound("Pedido no encontrado.");

            var items = await _db.OrderItems.AsNoTracking()
                .Where(i => i.OrderId == id)
                .Select(i => new { i.Id, i.ProductId, i.Product.Name, i.Product.ImageUrl, i.Price, i.Quantity })
                .ToListAsync();
            return Ok(items);
        }

        // GET: api/orders/quote?coupon=BIENVENIDA10
        // Calcula el carrito de quien pregunta. El carrito y el pago usan estas mismas cifras
        [HttpGet("quote")]
        public async Task<IActionResult> Quote(string? coupon) => Ok(await _pedidos.CotizarAsync(UsuarioActual, coupon));

        // POST: api/orders/checkout
        [HttpPost("checkout")]
        public async Task<IActionResult> Checkout([FromBody] CheckoutRequest request)
        {
            // Cada persona solo puede comprar con su propio carrito
            if (request.UserId != UsuarioActual) return Forbid();
            var numero = await _pedidos.ComprarAsync(request, $"{Request.Scheme}://{Request.Host}");
            return Ok(new { message = "Compra procesada.", orderId = numero });
        }

        // POST: api/orders/send?orderId=5
        [HttpPost("send")]
        [Authorize(Roles = "Admin,Supervisor")]
        public async Task<IActionResult> SendOrder(int orderId, [FromBody] SendOrderRequest req)
        {
            var pedido = await _pedidos.EnviarAsync(orderId, req.EstimatedTime);
            var llegada = await TextoParaCorreo(req.EstimatedTime, pedido.UserId);
            await _correo.SendEmailAsync(pedido.User.Email, $"Tu pedido #{pedido.Id} fue enviado", PlantillasCorreo.PedidoEnviado(pedido.Id, llegada));
            return Ok("Pedido enviado.");
        }

        // POST: api/orders/cancel?orderId=5
        [HttpPost("cancel")]
        [Authorize(Roles = "Admin,Supervisor")]
        public async Task<IActionResult> CancelOrder(int orderId, [FromBody] CancelOrderRequest req)
        {
            var pedido = await _pedidos.CancelarAsync(orderId, req.CancelReason);
            var motivo = await TextoParaCorreo(req.CancelReason, pedido.UserId);
            await _correo.SendEmailAsync(pedido.User.Email, $"Tu pedido #{pedido.Id} fue cancelado", PlantillasCorreo.PedidoCancelado(pedido.Id, motivo));
            return Ok("Pedido cancelado. Los productos volvieron al stock.");
        }
    }
}
