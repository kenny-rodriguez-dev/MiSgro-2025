using Aplicacion.Puertos.Entrada;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Proyecto_ecommerce.Controllers
{
    // Imágenes extra de los productos
    public class ProductImagesController : ControladorBase
    {
        private readonly ICatalogo _catalogo;

        public ProductImagesController(ICatalogo catalogo) => _catalogo = catalogo;

        // GET: api/productimages/{productId}
        [HttpGet("{productId}")]
        public async Task<IActionResult> GetProductImages(int productId) => Ok(await _catalogo.ImagenesAsync(productId));

        // POST: api/productimages/{productId}
        // Llegan varios archivos, varias direcciones o las dos cosas
        [HttpPost("{productId}")]
        [Authorize(Roles = "Admin")]
        [RequestSizeLimit(200_000_000)]
        public async Task<IActionResult> AddImagesToProduct(int productId)
        {
            if (!Request.HasFormContentType) return BadRequest("Debe enviar multipart/form-data.");
            var formulario = await Request.ReadFormAsync();
            await _catalogo.AgregarImagenesAsync(productId, formulario.Files.Select(f => f.AArchivo()).ToList(), formulario["imageUrl"].ToArray());
            return Ok("Imágenes agregadas correctamente.");
        }

        // DELETE: api/productimages/{productId}/{imageId}
        [HttpDelete("{productId}/{imageId}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteImageFromProduct(int productId, int imageId)
        {
            await _catalogo.BorrarImagenAsync(productId, imageId);
            return NoContent();
        }
    }
}
