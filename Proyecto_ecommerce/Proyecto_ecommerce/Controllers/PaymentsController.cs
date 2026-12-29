using Aplicacion.Puertos.Entrada;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Proyecto_ecommerce.Controllers
{
    // Pagos con PayPal
    [Authorize]
    public class PaymentsController : ControladorBase
    {
        private readonly IPedidos _pedidos;

        public PaymentsController(IPedidos pedidos) => _pedidos = pedidos;

        // GET: api/payments/config
        [HttpGet("config")]
        public IActionResult Config() => Ok(new { paypalClientId = _pedidos.ClavePublicaDePayPal });

        // POST: api/payments/paypal?coupon=BIENVENIDA10
        [HttpPost("paypal")]
        public async Task<IActionResult> CrearOrden(string? coupon) => Ok(new { id = await _pedidos.CrearOrdenDePayPalAsync(Quien.Id, coupon) });
    }
}
