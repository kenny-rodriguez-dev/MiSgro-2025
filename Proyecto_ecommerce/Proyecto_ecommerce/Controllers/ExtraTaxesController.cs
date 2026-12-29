using Aplicacion.Puertos.Entrada;
using Dominio.Entidades;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Proyecto_ecommerce.Controllers
{
    // Impuestos extra. Verlos es público, cambiarlos es solo para el Admin
    public class ExtraTaxesController : ControladorBase
    {
        private readonly IAjustes _ajustes;

        public ExtraTaxesController(IAjustes ajustes) => _ajustes = ajustes;

        // GET: api/extrataxes
        [HttpGet]
        public async Task<IActionResult> GetAll() => Ok(await _ajustes.ImpuestosAsync());

        // POST: api/extrataxes
        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> CreateExtraTax([FromBody] ExtraTax tax) => Ok(await _ajustes.CrearImpuestoAsync(tax));

        // PUT: api/extrataxes/{id}
        [HttpPut("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> UpdateExtraTax(int id, [FromBody] ExtraTax datos) => Ok(await _ajustes.EditarImpuestoAsync(id, datos));

        // DELETE: api/extrataxes/{id}
        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteExtraTax(int id)
        {
            await _ajustes.BorrarImpuestoAsync(id);
            return NoContent();
        }
    }
}
