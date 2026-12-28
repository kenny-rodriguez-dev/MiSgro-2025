using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Proyecto_ecommerce.Data;
using Proyecto_ecommerce.Models;

namespace Proyecto_ecommerce.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class CartController : ControllerBase
    {
        private readonly AppDbContext _db;

        public CartController(AppDbContext db)
        {
            _db = db;
        }

        // GET: api/cart?userId=1
        // => devolvemos { id, name, price, imageUrl, stock, discount info, quantity, ... }
        [HttpGet]
        public async Task<IActionResult> GetCart(int userId)
        {
            // Unimos CartItems con Products para retornar más info
            var query = from c in _db.CartItems
                        join p in _db.Products on c.ProductId equals p.Id
                        where c.UserId == userId
                        select new
                        {
                            productId = p.Id,
                            name = p.Name,
                            description = p.Description,
                            price = p.Price,
                            imageUrl = p.ImageUrl,
                            stock = p.Stock,
                            discountPercent = p.DiscountPercent,
                            isDiscountActive = p.IsDiscountActive,
                            quantity = c.Quantity
                        };

            var items = await query.ToListAsync();
            return Ok(items);
        }

        // POST: api/cart?userId=1&productId=2&qty=1
        [HttpPost]
        public async Task<IActionResult> AddToCart(int userId, int productId, int qty = 1)
        {
            if (qty < 1) return BadRequest("La cantidad debe ser al menos 1.");
            var stock = await _db.Products.Where(p => p.Id == productId).Select(p => (int?)p.Stock).FirstOrDefaultAsync();
            if (stock == null) return NotFound("Producto no encontrado.");

            var cartItem = await _db.CartItems
                .FirstOrDefaultAsync(c => c.UserId == userId && c.ProductId == productId);
            // No se puede llevar más de lo que hay
            if ((cartItem?.Quantity ?? 0) + qty > stock) return BadRequest($"Solo quedan {stock} unidades.");

            if (cartItem == null)
            {
                cartItem = new CartItem { UserId = userId, ProductId = productId, Quantity = qty };
                _db.CartItems.Add(cartItem);
            }
            else
            {
                cartItem.Quantity += qty;
            }

            await _db.SaveChangesAsync();
            return Ok("Agregado al carrito.");
        }

        // PUT: api/cart?userId=1&productId=2&qty=3
        // Cambia la cantidad de un producto que ya está en el carrito
        [HttpPut]
        public async Task<IActionResult> UpdateQuantity(int userId, int productId, int qty)
        {
            if (qty < 1) return BadRequest("La cantidad debe ser al menos 1.");
            var item = await _db.CartItems.FirstOrDefaultAsync(c => c.UserId == userId && c.ProductId == productId);
            if (item == null) return NotFound("No existe en el carrito.");
            var stock = await _db.Products.Where(p => p.Id == productId).Select(p => p.Stock).FirstOrDefaultAsync();
            if (qty > stock) return BadRequest($"Solo quedan {stock} unidades.");

            item.Quantity = qty;
            await _db.SaveChangesAsync();
            return Ok("Cantidad actualizada.");
        }

        // DELETE: api/cart?userId=1&productId=2
        [HttpDelete]
        public async Task<IActionResult> RemoveFromCart(int userId, int productId)
        {
            var item = await _db.CartItems
                .FirstOrDefaultAsync(c => c.UserId == userId && c.ProductId == productId);

            if (item == null) return NotFound("No existe en el carrito.");

            _db.CartItems.Remove(item);
            await _db.SaveChangesAsync();
            return NoContent();
        }
    }
}
