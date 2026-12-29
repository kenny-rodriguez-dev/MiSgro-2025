using Aplicacion.Dtos;
using Aplicacion.Puertos.Entrada;
using Aplicacion.Puertos.Salida;
using Dominio.Entidades;
using Dominio.Reglas;

namespace Aplicacion.CasosDeUso
{
    // Administración de cupones. El cliente los usa al comprar, en Pedidos
    public class Cupones : ICupones
    {
        private readonly IRepositorioCupones _cupones;
        private readonly IUnidadDeTrabajo _trabajo;

        public Cupones(IRepositorioCupones cupones, IUnidadDeTrabajo trabajo)
        {
            _cupones = cupones;
            _trabajo = trabajo;
        }

        public Task<List<Coupon>> ListarAsync() => _cupones.ListarAsync();

        public async Task<Coupon> CrearAsync(CouponRequest datos)
        {
            var cupon = new Coupon();
            await CopiarAsync(datos, cupon);
            _cupones.Agregar(cupon);
            await _trabajo.GuardarAsync();
            return cupon;
        }

        public async Task<Coupon> EditarAsync(int id, CouponRequest datos)
        {
            var cupon = await ObtenerAsync(id);
            await CopiarAsync(datos, cupon);
            await _trabajo.GuardarAsync();
            return cupon;
        }

        // Los pedidos guardan el código como texto, así que borrar el cupón no los afecta
        public async Task BorrarAsync(int id)
        {
            _cupones.Quitar(await ObtenerAsync(id));
            await _trabajo.GuardarAsync();
        }

        private async Task<Coupon> ObtenerAsync(int id) =>
            await _cupones.ObtenerAsync(id) ?? throw ReglaDeNegocioException.NoEncontrado("Cupón no encontrado.");

        // Revisa los datos y los pasa al cupón
        private async Task CopiarAsync(CouponRequest datos, Coupon cupon)
        {
            var codigo = datos.Code.ToUpperInvariant();
            var repetido = await _cupones.PorCodigoAsync(codigo);
            if (repetido != null && repetido.Id != cupon.Id) throw new ReglaDeNegocioException("Ya existe un cupón con ese código.");

            cupon.Code = codigo;
            cupon.DiscountPercent = datos.DiscountPercent;
            cupon.MinSubtotal = datos.MinSubtotal;
            cupon.MaxUses = datos.MaxUses;
            cupon.ExpiresAt = datos.ExpiresAt?.ToUniversalTime();
            cupon.IsActive = datos.IsActive;
        }
    }
}
