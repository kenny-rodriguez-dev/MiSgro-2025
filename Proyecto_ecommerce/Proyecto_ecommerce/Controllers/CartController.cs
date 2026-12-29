using Aplicacion.Puertos.Entrada;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Proyecto_ecommerce.Controllers
{
    // Carrito
    [Authorize]
    public class CartController : ControladorBase
    {
        private readonly ICarrito _carrito;

        public CartController(ICarrito carrito) => _carrito = carrito;

        // GET: api/cart?userId=1
        [HttpGet]
        public async Task<IActionResult> GetCart(int userId) => Ok(await _carrito.VerAsync(userId));

        // POST: api/cart?userId=1&productId=2&qty=1
        [HttpPost]
        public async Task<IActionResult> AddToCart(int userId, int productId, int qty = 1)
        {
            await _carrito.AgregarAsync(userId, productId, qty);
            return Ok("Agregado al carrito.");
        }

        // PUT: api/cart?userId=1&productId=2&qty=3
        // Cambia la cantidad de un producto que ya está en el carrito
        [HttpPut]
        public async Task<IActionResult> UpdateQuantity(int userId, int productId, int qty)
        {
            await _carrito.CambiarCantidadAsync(userId, productId, qty);
            return Ok("Cantidad actualizada.");
        }

        // DELETE: api/cart?userId=1&productId=2
        [HttpDelete]
        public async Task<IActionResult> RemoveFromCart(int userId, int productId)
        {
            await _carrito.QuitarAsync(userId, productId);
            return NoContent();
        }
    }
}
