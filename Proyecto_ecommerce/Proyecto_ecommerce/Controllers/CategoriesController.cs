using Aplicacion.Dtos;
using Aplicacion.Puertos.Entrada;
using Dominio.Entidades;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Proyecto_ecommerce.Controllers
{
    // Leer es público. Crear, editar y borrar es solo para el Admin
    public class CategoriesController : ControladorBase
    {
        private readonly ICategorias _categorias;

        public CategoriesController(ICategorias categorias) => _categorias = categorias;

        // GET: api/categories
        [HttpGet]
        public async Task<IActionResult> GetAll() => Ok(await _categorias.ListarAsync());

        // GET: api/categories/{id}/products
        [HttpGet("{id}/products")]
        public async Task<IActionResult> GetProductsByCategory(int id) => Ok(await _categorias.ProductosAsync(id));

        [HttpGet("productcat")]
        public async Task<IActionResult> GetProductCategories([FromQuery] int productId) => Ok(await _categorias.DeProductoAsync(productId));

        [HttpGet("allassignments")]
        public async Task<IActionResult> GetAllAssignments() => Ok(await _categorias.AsignacionesAsync());

        // POST: api/categories
        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> CreateCategory([FromBody] Category cat) => Ok(await _categorias.CrearAsync(cat.Name));

        // POST: api/categories/assign?productId=xx
        [HttpPost("assign")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> AssignCategories([FromQuery] int productId, [FromBody] AssignCategoryRequest req)
        {
            await _categorias.AsignarAsync(productId, req.CategoryIds ?? new List<int>());
            return Ok("Categorías asignadas correctamente.");
        }

        // PUT: api/categories/{id}
        [HttpPut("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> UpdateCategory(int id, [FromBody] Category cat)
        {
            await _categorias.EditarAsync(id, cat.Name);
            return NoContent();
        }

        // DELETE: api/categories/{id}
        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteCategory(int id)
        {
            await _categorias.BorrarAsync(id);
            return NoContent();
        }
    }
}
