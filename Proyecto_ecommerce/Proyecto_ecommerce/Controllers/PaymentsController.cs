using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Proyecto_ecommerce.Services;

namespace Proyecto_ecommerce.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class PaymentsController : ControllerBase
    {
        private readonly PedidoService _pedidos;
        private readonly IPayPalService _paypal;

        public PaymentsController(PedidoService pedidos, IPayPalService paypal)
        {
            _pedidos = pedidos;
            _paypal = paypal;
        }

        // GET: api/payments/config
        // La página lo usa para saber si debe mostrar el botón de PayPal
        [HttpGet("config")]
        public IActionResult Config() => Ok(new { paypalClientId = _paypal.ClientId });

        // POST: api/payments/paypal?coupon=BIENVENIDA10
        // El monto lo calcula la API con el carrito guardado: el navegador no puede cambiarlo
        [HttpPost("paypal")]
        public async Task<IActionResult> CrearOrden(string? coupon)
        {
            var cuentas = await _pedidos.CotizarAsync(int.Parse(User.FindFirst("userId")!.Value), coupon);
            return Ok(new { id = await _paypal.CrearOrdenAsync(cuentas.Total) });
        }
    }
}
