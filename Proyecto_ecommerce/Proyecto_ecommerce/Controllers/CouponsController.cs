using Aplicacion.Dtos;
using Aplicacion.Puertos.Entrada;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Proyecto_ecommerce.Controllers
{
    // Administración de cupones. El cliente los usa en el carrito, por medio de api/orders/quote
    [Authorize(Roles = "Admin")]
    public class CouponsController : ControladorBase
    {
        private readonly ICupones _cupones;

        public CouponsController(ICupones cupones) => _cupones = cupones;

        [HttpGet]
        public async Task<IActionResult> GetAll() => Ok(await _cupones.ListarAsync());

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CouponRequest datos) => Ok(await _cupones.CrearAsync(datos));

        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, [FromBody] CouponRequest datos) => Ok(await _cupones.EditarAsync(id, datos));

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            await _cupones.BorrarAsync(id);
            return NoContent();
        }
    }
}
