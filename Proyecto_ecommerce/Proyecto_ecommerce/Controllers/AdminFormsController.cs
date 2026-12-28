using Aplicacion.Puertos.Entrada;
using Dominio.Entidades;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Proyecto_ecommerce.Controllers
{
    // Lo que llenaron los clientes en sus formularios
    [Authorize(Roles = "Admin,Supervisor")]
    public class AdminFormsController : ControladorBase
    {
        private readonly IAdministracion _administracion;

        public AdminFormsController(IAdministracion administracion) => _administracion = administracion;

        // GET: api/adminforms/orders (datos de envío, facturación y cliente de los pedidos)
        [HttpGet("orders")]
        public async Task<IActionResult> GetAllOrderForms() => Ok(await _administracion.EntregasAsync(Quien));

        [HttpGet("addresses")]
        public async Task<IActionResult> GetAllAddresses() => Ok(await _administracion.DatosDeClientesAsync<ShippingAddress>(Quien));

        [HttpGet("billing")]
        public async Task<IActionResult> GetAllBilling() => Ok(await _administracion.DatosDeClientesAsync<BillingDetail>(Quien));

        [HttpGet("clients")]
        public async Task<IActionResult> GetAllClients() => Ok(await _administracion.DatosDeClientesAsync<ClientData>(Quien));
    }
}
