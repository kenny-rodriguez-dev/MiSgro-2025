using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Proyecto_ecommerce.Data;
using Proyecto_ecommerce.Dtos;
using Proyecto_ecommerce.Models;
using Proyecto_ecommerce.Services;
using Microsoft.AspNetCore.Authorization;

namespace Proyecto_ecommerce.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ProductsController : ControllerBase
    {
        // Con esta cantidad o menos, se avisa que el producto se está agotando
        private const int StockBajo = 5;

        private readonly AppDbContext _db;
        private readonly IWebHostEnvironment _env;

        public ProductsController(AppDbContext db, IWebHostEnvironment env)
        {
            _db = db;
            _env = env;
        }

        // GET: api/products - Público
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Product>>> GetAll()
        {
            var products = await _db.Products.ToListAsync();
            return Ok(products);
        }

        // GET: api/products/5 - Público
        [HttpGet("{id}")]
        public async Task<ActionResult<Product>> GetOne(int id)
        {
            var product = await _db.Products.FindAsync(id);
            if (product == null)
                return NotFound("Producto no encontrado.");
            return Ok(product);
        }

        // POST: api/products
        // Llega como formulario porque puede traer el archivo de la imagen
        [HttpPost]
        [Authorize(Roles = "Admin")]
        [RequestSizeLimit(20_000_000)]
        public async Task<IActionResult> CreateProduct([FromForm] ProductRequest datos)
        {
            var problema = RevisarImagen(datos);
            if (problema != null) return BadRequest(problema);
            if (datos.File == null && string.IsNullOrWhiteSpace(datos.ImageUrl)) return BadRequest("Agrega una imagen, por dirección o por archivo.");

            var producto = new Product { CreatedAt = DateTime.UtcNow };
            await CopiarAsync(datos, producto);
            _db.Products.Add(producto);
            await _db.SaveChangesAsync();
            return CreatedAtAction(nameof(GetOne), new { id = producto.Id }, producto);
        }

        // PUT: api/products/5
        [HttpPut("{id}")]
        [Authorize(Roles = "Admin")]
        [RequestSizeLimit(20_000_000)]
        public async Task<IActionResult> UpdateProduct(int id, [FromForm] ProductRequest datos)
        {
            var producto = await _db.Products.FindAsync(id);
            if (producto == null) return NotFound("Producto no encontrado.");
            var problema = RevisarImagen(datos);
            if (problema != null) return BadRequest(problema);

            await CopiarAsync(datos, producto);
            await _db.SaveChangesAsync();
            return NoContent();
        }

        // Dice qué está mal con la imagen, o null si todo está bien
        private static string? RevisarImagen(ProductRequest datos)
        {
            if (datos.File == null) return null;
            if (!string.IsNullOrWhiteSpace(datos.ImageUrl)) return "Usa una dirección o un archivo, no los dos.";
            return ImagenesPermitidas.EsImagen(datos.File.FileName) ? null : ImagenesPermitidas.Mensaje;
        }

        // Pasa los datos del formulario al producto. Si no llega una imagen nueva, conserva la que tenía
        private async Task CopiarAsync(ProductRequest datos, Product producto)
        {
            producto.Name = datos.Name.Trim();
            producto.ShortDescription = datos.ShortDescription;
            producto.Description = datos.Description ?? "";
            producto.Price = datos.Price;
            producto.Stock = datos.Stock;
            producto.DiscountPercent = datos.DiscountPercent;
            producto.IsDiscountActive = datos.IsDiscountActive;

            var anterior = producto.ImageUrl;
            if (datos.File != null)
            {
                var nombre = Path.GetRandomFileName() + Path.GetExtension(datos.File.FileName).ToLowerInvariant();
                var carpeta = Path.Combine(_env.WebRootPath, "images");
                Directory.CreateDirectory(carpeta);
                await using (var destino = System.IO.File.Create(Path.Combine(carpeta, nombre)))
                    await datos.File.CopyToAsync(destino);
                producto.ImageUrl = $"/images/{nombre}";
            }
            else if (!string.IsNullOrWhiteSpace(datos.ImageUrl))
                producto.ImageUrl = datos.ImageUrl.Trim();

            // Borra del servidor la imagen que ya no se usa
            if (!string.IsNullOrEmpty(anterior) && anterior != producto.ImageUrl) ArchivosDeImagen.Borrar(_env, anterior);
        }

        // DELETE: api/products/5
        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteProduct(int id)
        {
            var product = await _db.Products.FindAsync(id);
            if (product == null)
                return NotFound();

            if (!string.IsNullOrEmpty(product.ImageUrl)) ArchivosDeImagen.Borrar(_env, product.ImageUrl);

            _db.Products.Remove(product);
            await _db.SaveChangesAsync();
            return NoContent();
        }

        // DELETE: api/products/{id}/image
        [HttpDelete("{id}/image")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteImage(int id)
        {
            var product = await _db.Products.FindAsync(id);
            if (product == null) return NotFound("Producto no encontrado.");

            if (!string.IsNullOrEmpty(product.ImageUrl)) ArchivosDeImagen.Borrar(_env, product.ImageUrl);

            product.ImageUrl = ""; // O null, dependiendo de tu modelo
            await _db.SaveChangesAsync();
            return Ok("Imagen principal borrada del producto.");
        }

        // GET: api/products/lowstock
        // Productos que se están agotando, para avisar en el panel
        [HttpGet("lowstock")]
        [Authorize(Roles = "Admin,Supervisor")]
        public async Task<IActionResult> GetLowStock()
        {
            var productos = await _db.Products
                .Where(p => p.Stock <= StockBajo)
                .OrderBy(p => p.Stock).ThenBy(p => p.Name)
                .Select(p => new { p.Id, p.Name, p.ImageUrl, p.Stock })
                .ToListAsync();
            return Ok(productos);
        }

        // GET: api/products/bestsellers
        // Los tres productos más vendidos, sin contar los pedidos cancelados
        [HttpGet("bestsellers")]
        [Authorize(Roles = "Admin,Supervisor")]
        public async Task<IActionResult> GetBestSellers()
        {
            var productos = await _db.OrderItems
                .Where(i => i.Order.Status != EstadoPedido.Cancelado)
                .GroupBy(i => new { i.Product.Id, i.Product.Name })
                .Select(g => new { g.Key.Id, g.Key.Name, sold = g.Sum(i => i.Quantity) })
                .OrderByDescending(p => p.sold)
                .Take(3)
                .ToListAsync();
            return Ok(productos);
        }

        // GET: api/products/search?term=xxx - Público
        [HttpGet("search")]
        public async Task<IActionResult> Search(string term)
        {
            if (string.IsNullOrWhiteSpace(term))
            {
                return Ok(new List<Product>());
            }
            var products = await _db.Products
                .Where(p => p.Name.Contains(term) || (p.ShortDescription != null && p.ShortDescription.Contains(term)))
                .ToListAsync();
            return Ok(products);
        }
    }
}
