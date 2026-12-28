using Aplicacion.Puertos.Entrada;
using Aplicacion.Puertos.Salida;
using Dominio.Entidades;
using Dominio.Reglas;

namespace Aplicacion.CasosDeUso
{
    // IVA, envío, descuento global e impuestos extra
    public class Ajustes : IAjustes
    {
        private const int MaximoImpuestos = 8;

        private readonly IRepositorioAjustes _ajustes;
        private readonly IUnidadDeTrabajo _trabajo;

        public Ajustes(IRepositorioAjustes ajustes, IUnidadDeTrabajo trabajo)
        {
            _ajustes = ajustes;
            _trabajo = trabajo;
        }

        public async Task<Setting> VerAsync()
        {
            var ajustes = await _ajustes.ObtenerAsync();
            if (ajustes != null) return ajustes;

            // La tienda es nueva: crea los ajustes con sus valores iniciales
            ajustes = new Setting();
            _ajustes.Agregar(ajustes);
            await _trabajo.GuardarAsync();
            return ajustes;
        }

        public async Task<Setting> CambiarAsync(Setting nuevos)
        {
            var ajustes = await VerAsync();
            ajustes.TaxRate = nuevos.TaxRate;
            ajustes.ShippingCost = nuevos.ShippingCost;
            ajustes.GlobalDiscountPercent = nuevos.GlobalDiscountPercent;
            await _trabajo.GuardarAsync();
            return ajustes;
        }

        public Task<List<ExtraTax>> ImpuestosAsync() => _ajustes.ImpuestosAsync();

        public async Task<ExtraTax> CrearImpuestoAsync(ExtraTax impuesto)
        {
            if (string.IsNullOrEmpty(impuesto.Name)) throw new ReglaDeNegocioException("Nombre no válido.");
            if ((await _ajustes.ImpuestosAsync()).Count >= MaximoImpuestos) throw new ReglaDeNegocioException("Límite de 8 impuestos extra alcanzado.");

            impuesto.Id = 0; // El número lo asigna la base de datos
            _ajustes.Agregar(impuesto);
            await _trabajo.GuardarAsync();
            return impuesto;
        }

        public async Task<ExtraTax> EditarImpuestoAsync(int id, ExtraTax datos)
        {
            var impuesto = await ImpuestoAsync(id);
            impuesto.Name = datos.Name;
            impuesto.IsPercentage = datos.IsPercentage;
            impuesto.Value = datos.Value;
            impuesto.IsActive = datos.IsActive;
            await _trabajo.GuardarAsync();
            return impuesto;
        }

        public async Task BorrarImpuestoAsync(int id)
        {
            _ajustes.Quitar(await ImpuestoAsync(id));
            await _trabajo.GuardarAsync();
        }

        private async Task<ExtraTax> ImpuestoAsync(int id) =>
            await _ajustes.ImpuestoAsync(id) ?? throw ReglaDeNegocioException.NoEncontrado("Impuesto extra no encontrado.");
    }
}
