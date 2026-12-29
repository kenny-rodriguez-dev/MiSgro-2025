using Aplicacion.Dtos;
using Aplicacion.Puertos.Entrada;
using Aplicacion.Puertos.Salida;
using Dominio.Entidades;
using Dominio.Reglas;

namespace Aplicacion.CasosDeUso
{
    // Opiniones de los productos
    public class Opiniones : IOpiniones
    {
        private readonly IRepositorioOpiniones _opiniones;
        private readonly IRepositorioPedidos _pedidos;
        private readonly IRepositorioUsuarios _usuarios;
        private readonly IAlmacenDeImagenes _imagenes;
        private readonly IUnidadDeTrabajo _trabajo;

        public Opiniones(IRepositorioOpiniones opiniones, IRepositorioPedidos pedidos, IRepositorioUsuarios usuarios, IAlmacenDeImagenes imagenes, IUnidadDeTrabajo trabajo)
        {
            _opiniones = opiniones;
            _pedidos = pedidos;
            _usuarios = usuarios;
            _imagenes = imagenes;
            _trabajo = trabajo;
        }

        public Task<List<ResumenDeOpinionesDto>> ResumenAsync() => _opiniones.ResumenAsync();

        // Opiniones de un producto, y si la persona puede dejar la suya
        public async Task<OpinionesDeProductoDto> DeProductoAsync(int productoId, int? quien)
        {
            var datos = await _opiniones.DeProductoAsync(productoId);
            var opiniones = datos.Select(d => new OpinionDto(
                d.Opinion.Id, d.Opinion.Rating, d.Opinion.Comment, d.Opinion.ImageUrl,
                HoraEcuador.Desde(d.Opinion.CreatedAt),
                // Solo se publica el nombre y la inicial del apellido
                string.IsNullOrEmpty(d.Apellido) ? d.Nombre : $"{d.Nombre} {d.Apellido[0]}.",
                d.Opinion.UserId == quien)).ToList();
            // Puede opinar quien compró el producto y todavía no ha opinado
            var puedeOpinar = quien != null && !opiniones.Any(o => o.IsMine) && await _pedidos.ComproAsync(quien.Value, productoId);
            return new OpinionesDeProductoDto(opiniones, puedeOpinar);
        }

        // Guarda una opinión
        public async Task PublicarAsync(int quien, int productoId, int estrellas, string comentario, ArchivoSubido? foto)
        {
            if (!await _pedidos.ComproAsync(quien, productoId)) throw new ReglaDeNegocioException("Solo puedes opinar sobre productos que compraste.");
            if (await _opiniones.YaOpinoAsync(quien, productoId)) throw new ReglaDeNegocioException("Ya opinaste sobre este producto.");

            string? direccion = null;
            if (foto != null)
            {
                // Las cuentas de prueba son públicas: no suben fotos, para que nadie publique algo indebido
                if (CuentasDePrueba.EsDePrueba((await _usuarios.ObtenerAsync(quien))?.Email))
                    throw new ReglaDeNegocioException("Con una cuenta de prueba no se pueden subir fotos.");
                direccion = await _imagenes.GuardarFotoAsync(foto);
            }

            _opiniones.Agregar(new Review { ProductId = productoId, UserId = quien, Rating = estrellas, Comment = comentario.Trim(), ImageUrl = direccion });
            await _trabajo.GuardarAsync();
        }

        // La borra su autor, o el personal de la tienda si es inapropiada
        public async Task BorrarAsync(Persona quien, int id)
        {
            var opinion = await _opiniones.ObtenerAsync(id) ?? throw ReglaDeNegocioException.NoEncontrado("Opinión no encontrada.");
            if (opinion.UserId != quien.Id && !quien.EsPersonal) throw ReglaDeNegocioException.SinPermiso();

            _opiniones.Quitar(opinion);
            await _trabajo.GuardarAsync();
            if (opinion.ImageUrl != null) _imagenes.Borrar(opinion.ImageUrl);
        }
    }
}
