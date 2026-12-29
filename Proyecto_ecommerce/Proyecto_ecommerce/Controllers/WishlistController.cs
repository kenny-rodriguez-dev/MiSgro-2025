using Aplicacion.Puertos.Entrada;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Proyecto_ecommerce.Controllers
{
    // Favoritos
    [Authorize]
    public class WishlistController : ControladorBase
    {
        private readonly ICarrito _carrito;

        public WishlistController(ICarrito carrito) => _carrito = carrito;

        // GET: api/wishlist?userId=1
        [HttpGet]
        public async Task<IActionResult> GetWishlist(int userId) => Ok(await _carrito.FavoritosAsync(userId));

        // POST: api/wishlist?userId=1&productId=2
        [HttpPost]
        public async Task<IActionResult> AddToWishlist(int userId, int productId)
        {
            await _carrito.AgregarFavoritoAsync(userId, productId);
            return Ok("Agregado a wishlist.");
        }

        // DELETE: api/wishlist?userId=1&productId=2
        [HttpDelete]
        public async Task<IActionResult> RemoveFromWishlist(int userId, int productId)
        {
            await _carrito.QuitarFavoritoAsync(userId, productId);
            return NoContent();
        }
    }
}
