using Aplicacion.Puertos.Entrada;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Proyecto_ecommerce.Formularios;

namespace Proyecto_ecommerce.Controllers
{
    // Opiniones de los productos
    public class ReviewsController : ControladorBase
    {
        private readonly IOpiniones _opiniones;

        public ReviewsController(IOpiniones opiniones) => _opiniones = opiniones;

        // GET: api/reviews/summary
        [HttpGet("summary")]
        public async Task<IActionResult> GetSummary() => Ok(await _opiniones.ResumenAsync());

        // GET: api/reviews/product/5
        // La puede ver cualquiera. Si hay una sesión iniciada, también dice si esa persona puede opinar
        [HttpGet("product/{productId:int}")]
        public async Task<IActionResult> GetByProduct(int productId) =>
            Ok(await _opiniones.DeProductoAsync(productId, Quien.Id == 0 ? null : Quien.Id));

        // POST: api/reviews/product/5 (formulario con rating, comment e image)
        [HttpPost("product/{productId:int}")]
        [Authorize]
        [RequestSizeLimit(3 * 1024 * 1024)]
        public async Task<IActionResult> Create(int productId, [FromForm] ReviewRequest datos)
        {
            await _opiniones.PublicarAsync(Quien.Id, productId, datos.Rating, datos.Comment, datos.Image?.AArchivo());
            return Ok("Gracias por tu opinión.");
        }

        // DELETE: api/reviews/5
        [HttpDelete("{id:int}")]
        [Authorize]
        public async Task<IActionResult> Delete(int id)
        {
            await _opiniones.BorrarAsync(Quien, id);
            return NoContent();
        }
    }
}
