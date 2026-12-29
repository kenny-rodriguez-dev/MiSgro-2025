using Aplicacion.Puertos.Entrada;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Proyecto_ecommerce.Formularios;

namespace Proyecto_ecommerce.Controllers
{
    // Productos
    public class ProductsController : ControladorBase
    {
        private readonly ICatalogo _catalogo;

        public ProductsController(ICatalogo catalogo) => _catalogo = catalogo;

        // GET: api/products
        [HttpGet]
        public async Task<IActionResult> GetAll() => Ok(await _catalogo.ProductosAsync());

        // GET: api/products/5
        [HttpGet("{id}")]
        public async Task<IActionResult> GetOne(int id) => Ok(await _catalogo.ProductoAsync(id));

        // GET: api/products/search?term=xxx
        [HttpGet("search")]
        public async Task<IActionResult> Search(string term) => Ok(await _catalogo.BuscarAsync(term));

        // POST: api/products
        [HttpPost]
        [Authorize(Roles = "Admin")]
        [RequestSizeLimit(20_000_000)]
        public async Task<IActionResult> CreateProduct([FromForm] ProductRequest datos)
        {
            var producto = await _catalogo.CrearAsync(datos.ADatos());
            return CreatedAtAction(nameof(GetOne), new { id = producto.Id }, producto);
        }

        // PUT: api/products/5
        [HttpPut("{id}")]
        [Authorize(Roles = "Admin")]
        [RequestSizeLimit(20_000_000)]
        public async Task<IActionResult> UpdateProduct(int id, [FromForm] ProductRequest datos)
        {
            await _catalogo.EditarAsync(id, datos.ADatos());
            return NoContent();
        }

        // DELETE: api/products/5
        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteProduct(int id)
        {
            await _catalogo.BorrarAsync(id);
            return NoContent();
        }

        // DELETE: api/products/{id}/image
        [HttpDelete("{id}/image")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteImage(int id)
        {
            await _catalogo.BorrarImagenPrincipalAsync(id);
            return Ok("Imagen principal borrada del producto.");
        }

        // GET: api/products/lowstock
        // Productos que se están agotando, para avisar en el panel
        [HttpGet("lowstock")]
        [Authorize(Roles = "Admin,Supervisor")]
        public async Task<IActionResult> GetLowStock() => Ok(await _catalogo.AgotandoseAsync());

        // GET: api/products/bestsellers
        [HttpGet("bestsellers")]
        [Authorize(Roles = "Admin,Supervisor")]
        public async Task<IActionResult> GetBestSellers() => Ok(await _catalogo.MasVendidosAsync());
    }
}
