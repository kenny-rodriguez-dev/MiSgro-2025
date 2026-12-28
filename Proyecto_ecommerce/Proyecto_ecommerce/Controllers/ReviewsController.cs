using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Proyecto_ecommerce.Data;
using Proyecto_ecommerce.Dtos;
using Proyecto_ecommerce.Models;
using Proyecto_ecommerce.Services;

namespace Proyecto_ecommerce.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ReviewsController : ControllerBase
    {
        private readonly AppDbContext _db;
        private readonly IWebHostEnvironment _entorno;

        public ReviewsController(AppDbContext db, IWebHostEnvironment entorno)
        {
            _db = db;
            _entorno = entorno;
        }

        // Número de quien inició sesión, o null si es un visitante
        private int? UsuarioActual => int.TryParse(User.FindFirst("userId")?.Value, out var id) ? id : null;

        // GET: api/reviews/summary
        // Promedio y cantidad de opiniones de cada producto, para las estrellas del catálogo
        [HttpGet("summary")]
        public async Task<IActionResult> GetSummary() =>
            Ok(await _db.Reviews
                .GroupBy(r => r.ProductId)
                .Select(g => new { productId = g.Key, average = g.Average(r => (double)r.Rating), count = g.Count() })
                .ToListAsync());

        // GET: api/reviews/product/5
        [HttpGet("product/{productId:int}")]
        public async Task<IActionResult> GetByProduct(int productId)
        {
            var datos = await (from r in _db.Reviews.AsNoTracking()
                               join u in _db.Users on r.UserId equals u.Id
                               where r.ProductId == productId
                               orderby r.CreatedAt descending
                               select new { r.Id, r.UserId, r.Rating, r.Comment, r.ImageUrl, r.CreatedAt, u.FirstName, u.LastName }).ToListAsync();

            var yo = UsuarioActual;
            var reviews = datos.Select(r => new
            {
                r.Id, r.Rating, r.Comment, r.ImageUrl,
                createdAt = HoraEcuador.Desde(r.CreatedAt),
                // Solo se publica el nombre y la inicial del apellido
                author = string.IsNullOrEmpty(r.LastName) ? r.FirstName : $"{r.FirstName} {r.LastName[0]}.",
                isMine = r.UserId == yo,
            });
            // Puede opinar quien compró el producto y todavía no ha opinado
            var canReview = yo != null && !datos.Any(r => r.UserId == yo) && await ComproAsync(yo.Value, productId);
            return Ok(new { reviews, canReview });
        }

        // POST: api/reviews/product/5 (formulario con rating, comment e image)
        [HttpPost("product/{productId:int}")]
        [Authorize]
        [RequestSizeLimit(3 * 1024 * 1024)]
        public async Task<IActionResult> Create(int productId, [FromForm] ReviewRequest datos)
        {
            var yo = UsuarioActual!.Value;
            if (!await ComproAsync(yo, productId)) return BadRequest("Solo puedes opinar sobre productos que compraste.");
            if (await _db.Reviews.AnyAsync(r => r.ProductId == productId && r.UserId == yo)) return BadRequest("Ya opinaste sobre este producto.");

            string? foto = null;
            if (datos.Image != null)
            {
                // Las cuentas de prueba son públicas: no suben fotos, para que nadie publique algo indebido
                var correo = await _db.Users.Where(u => u.Id == yo).Select(u => u.Email).FirstAsync();
                if (CuentasDePrueba.EsDePrueba(correo)) return BadRequest("Con una cuenta de prueba no se pueden subir fotos.");
                foto = await ArchivosDeImagen.GuardarAsync(_entorno, datos.Image, "reviews");
            }

            _db.Reviews.Add(new Review { ProductId = productId, UserId = yo, Rating = datos.Rating, Comment = datos.Comment.Trim(), ImageUrl = foto });
            await _db.SaveChangesAsync();
            return Ok("Gracias por tu opinión.");
        }

        // DELETE: api/reviews/5
        // La borra su autor, o el personal de la tienda si es inapropiada
        [HttpDelete("{id:int}")]
        [Authorize]
        public async Task<IActionResult> Delete(int id)
        {
            var opinion = await _db.Reviews.FindAsync(id);
            if (opinion == null) return NotFound("Opinión no encontrada.");
            if (opinion.UserId != UsuarioActual && !User.IsInRole("Admin") && !User.IsInRole("Supervisor")) return Forbid();

            _db.Reviews.Remove(opinion);
            await _db.SaveChangesAsync();
            if (opinion.ImageUrl != null) ArchivosDeImagen.Borrar(_entorno, opinion.ImageUrl);
            return NoContent();
        }

        // Los pedidos cancelados no cuentan como compra
        private Task<bool> ComproAsync(int userId, int productId) =>
            _db.OrderItems.AnyAsync(i => i.ProductId == productId && i.Order.UserId == userId && i.Order.Status != EstadoPedido.Cancelado);
    }
}
