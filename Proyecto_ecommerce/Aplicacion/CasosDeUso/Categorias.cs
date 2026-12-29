using Aplicacion.Puertos.Entrada;
using Aplicacion.Puertos.Salida;
using Dominio.Entidades;
using Dominio.Reglas;

namespace Aplicacion.CasosDeUso
{
    // Categorías de los productos
    public class Categorias : ICategorias
    {
        private readonly IRepositorioCategorias _categorias;
        private readonly IRepositorioProductos _productos;
        private readonly IUnidadDeTrabajo _trabajo;

        public Categorias(IRepositorioCategorias categorias, IRepositorioProductos productos, IUnidadDeTrabajo trabajo)
        {
            _categorias = categorias;
            _productos = productos;
            _trabajo = trabajo;
        }

        public Task<List<Category>> ListarAsync() => _categorias.ListarAsync();
        public Task<List<Product>> ProductosAsync(int categoriaId) => _productos.DeCategoriaAsync(categoriaId);
        public Task<List<int>> DeProductoAsync(int productoId) => _categorias.DeProductoAsync(productoId);
        public Task<List<ProductCategory>> AsignacionesAsync() => _categorias.AsignacionesAsync();

        public async Task<Category> CrearAsync(string? nombre)
        {
            if (string.IsNullOrEmpty(nombre)) throw new ReglaDeNegocioException("Nombre de la categoría inválido.");
            var categoria = new Category { Name = nombre };
            _categorias.Agregar(categoria);
            await _trabajo.GuardarAsync();
            return categoria;
        }

        public async Task EditarAsync(int id, string? nombre)
        {
            var categoria = await ObtenerAsync(id);
            if (string.IsNullOrEmpty(nombre)) throw new ReglaDeNegocioException("Nombre inválido.");
            categoria.Name = nombre;
            await _trabajo.GuardarAsync();
        }

        // Los productos no se borran, solo dejan de pertenecer a la categoría
        public async Task BorrarAsync(int id) => await _categorias.BorrarAsync(await ObtenerAsync(id));

        // Cambia las categorías de un producto
        public async Task AsignarAsync(int productoId, IReadOnlyCollection<int> categorias)
        {
            if (await _productos.ObtenerAsync(productoId) == null) throw ReglaDeNegocioException.NoEncontrado("Producto no encontrado.");
            await _categorias.ReemplazarDeProductoAsync(productoId, categorias);
            await _trabajo.GuardarAsync();
        }

        private async Task<Category> ObtenerAsync(int id) =>
            await _categorias.ObtenerAsync(id) ?? throw ReglaDeNegocioException.NoEncontrado("Categoría no encontrada.");
    }
}
