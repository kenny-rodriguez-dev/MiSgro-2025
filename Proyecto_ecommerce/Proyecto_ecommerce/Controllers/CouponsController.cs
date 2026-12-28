using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Proyecto_ecommerce.Data;
using Proyecto_ecommerce.Dtos;
using Proyecto_ecommerce.Models;

namespace Proyecto_ecommerce.Controllers
{
    // Administración de cupones. El cliente los usa en el carrito, por medio de api/orders/quote
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Admin")]
    public class CouponsController : ControllerBase
    {
        private readonly AppDbContext _db;

        public CouponsController(AppDbContext db) => _db = db;

        [HttpGet]
        public async Task<IActionResult> GetAll() => Ok(await _db.Coupons.AsNoTracking().OrderByDescending(c => c.Id).ToListAsync());

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CouponRequest datos)
        {
            var codigo = datos.Code.ToUpperInvariant();
            if (await _db.Coupons.AnyAsync(c => c.Code == codigo)) return BadRequest("Ya existe un cupón con ese código.");
            var cupon = new Coupon();
            Copiar(datos, cupon);
            _db.Coupons.Add(cupon);
            await _db.SaveChangesAsync();
            return Ok(cupon);
        }

        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, [FromBody] CouponRequest datos)
        {
            var cupon = await _db.Coupons.FindAsync(id);
            if (cupon == null) return NotFound("Cupón no encontrado.");
            var codigo = datos.Code.ToUpperInvariant();
            if (await _db.Coupons.AnyAsync(c => c.Code == codigo && c.Id != id)) return BadRequest("Ya existe un cupón con ese código.");
            Copiar(datos, cupon);
            await _db.SaveChangesAsync();
            return Ok(cupon);
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var cupon = await _db.Coupons.FindAsync(id);
            if (cupon == null) return NotFound("Cupón no encontrado.");
            // Los pedidos guardan el código como texto, así que borrar el cupón no los afecta
            _db.Coupons.Remove(cupon);
            await _db.SaveChangesAsync();
            return NoContent();
        }

        private static void Copiar(CouponRequest datos, Coupon cupon)
        {
            cupon.Code = datos.Code.ToUpperInvariant();
            cupon.DiscountPercent = datos.DiscountPercent;
            cupon.MinSubtotal = datos.MinSubtotal;
            cupon.MaxUses = datos.MaxUses;
            cupon.ExpiresAt = datos.ExpiresAt?.ToUniversalTime();
            cupon.IsActive = datos.IsActive;
        }
    }
}
