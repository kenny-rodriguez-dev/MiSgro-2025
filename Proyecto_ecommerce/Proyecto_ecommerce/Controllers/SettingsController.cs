using Aplicacion.Puertos.Entrada;
using Dominio.Entidades;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Proyecto_ecommerce.Controllers
{
    // IVA, envío y descuento de la tienda
    public class SettingsController : ControladorBase
    {
        private readonly IAjustes _ajustes;

        public SettingsController(IAjustes ajustes) => _ajustes = ajustes;

        // GET: api/settings
        // Es público porque la página necesita saber el IVA y el envío
        [HttpGet]
        public async Task<IActionResult> GetSettings() => Ok(await _ajustes.VerAsync());

        // PUT: api/settings
        [HttpPut]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> UpdateSettings([FromBody] Setting datos) => Ok(await _ajustes.CambiarAsync(datos));
    }
}
