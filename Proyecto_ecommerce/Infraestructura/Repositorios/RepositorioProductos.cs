using Aplicacion.Dtos;
using Aplicacion.Puertos.Salida;
using Dominio.Entidades;
using Dominio.Reglas;
using Infraestructura.Datos;
using Microsoft.EntityFrameworkCore;

namespace Infraestructura.Repositorios
{
    // Consultas de los productos
    public class RepositorioProductos : IRepositorioProductos
    {
        private readonly AppDbContext _db;

        public RepositorioProductos(AppDbContext db) => _db = db;

        public Task<List<Product>> ListarAsync() => _db.Products.AsNoTracking().ToListAsync();

        public Task<List<Product>> BuscarAsync(string texto) =>
            _db.Products.AsNoTracking()
                .Where(p => p.Name.Contains(texto) || (p.ShortDescription != null && p.ShortDescription.Contains(texto)))
                .ToListAsync();

        public Task<List<Product>> DeCategoriaAsync(int categoriaId) =>
            _db.Products.AsNoTracking()
                .Where(p => _db.ProductCategories.Any(pc => pc.CategoryId == categoriaId && pc.ProductId == p.Id))
                .ToListAsync();

        public Task<List<ProductoAgotandoseDto>> ConStockHastaAsync(int cantidad) =>
            _db.Products
                .Where(p => p.Stock <= cantidad)
                .OrderBy(p => p.Stock).ThenBy(p => p.Name)
                .Select(p => new ProductoAgotandoseDto(p.Id, p.Name, p.ImageUrl, p.Stock))
                .ToListAsync();

        // Sin contar los pedidos cancelados
        public async Task<List<ProductoVendidoDto>> MasVendidosAsync(int cuantos)
        {
            var productos = await _db.OrderItems
                .Where(i => i.Order.Status != EstadoPedido.Cancelado)
                .GroupBy(i => new { i.Product.Id, i.Product.Name })
                .Select(g => new { g.Key.Id, g.Key.Name, Vendidos = g.Sum(i => i.Quantity) })
                .OrderByDescending(p => p.Vendidos)
                .Take(cuantos)
                .ToListAsync();
            return productos.Select(p => new ProductoVendidoDto(p.Id, p.Name, p.Vendidos)).ToList();
        }

        public async Task<Product?> ObtenerAsync(int id) => await _db.Products.FindAsync(id);
        public void Agregar(Product producto) => _db.Products.Add(producto);
        public void Quitar(Product producto) => _db.Products.Remove(producto);

        // La condición y la resta van en una sola orden SQL, para que dos compras a la vez no usen la misma unidad
        public async Task<bool> ReservarStockAsync(int productoId, int cantidad) =>
            await _db.Products
                .Where(p => p.Id == productoId && p.Stock >= cantidad)
                .ExecuteUpdateAsync(p => p.SetProperty(x => x.Stock, x => x.Stock - cantidad)) > 0;

        public Task DevolverStockAsync(int productoId, int cantidad) =>
            _db.Products
                .Where(p => p.Id == productoId)
                .ExecuteUpdateAsync(p => p.SetProperty(x => x.Stock, x => x.Stock + cantidad));

        public Task<List<ProductImage>> ImagenesAsync(int productoId) =>
            _db.ProductImages.AsNoTracking().Where(i => i.ProductId == productoId).OrderBy(i => i.Id).ToListAsync();
        public Task<ProductImage?> ImagenAsync(int productoId, int imagenId) =>
            _db.ProductImages.FirstOrDefaultAsync(i => i.Id == imagenId && i.ProductId == productoId);
        public void Agregar(IEnumerable<ProductImage> imagenes) => _db.ProductImages.AddRange(imagenes);
        public void Quitar(ProductImage imagen) => _db.ProductImages.Remove(imagen);
    }

    // Consultas de las categorías
    public class RepositorioCategorias : IRepositorioCategorias
    {
        private readonly AppDbContext _db;

        public RepositorioCategorias(AppDbContext db) => _db = db;

        public Task<List<Category>> ListarAsync() => _db.Categories.AsNoTracking().ToListAsync();
        public async Task<Category?> ObtenerAsync(int id) => await _db.Categories.FindAsync(id);
        public void Agregar(Category categoria) => _db.Categories.Add(categoria);

        public async Task BorrarAsync(Category categoria)
        {
            _db.ProductCategories.RemoveRange(await _db.ProductCategories.Where(pc => pc.CategoryId == categoria.Id).ToListAsync());
            _db.Categories.Remove(categoria);
            try
            {
                await _db.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                // Otra persona la borró en ese mismo momento
                throw new ReglaDeNegocioException("La categoría ya fue eliminada o modificada.");
            }
        }

        public Task<List<ProductCategory>> AsignacionesAsync() => _db.ProductCategories.AsNoTracking().ToListAsync();
        public Task<List<int>> DeProductoAsync(int productoId) =>
            _db.ProductCategories.Where(pc => pc.ProductId == productoId).Select(pc => pc.CategoryId).ToListAsync();

        public async Task ReemplazarDeProductoAsync(int productoId, IEnumerable<int> categorias)
        {
            var actuales = await _db.ProductCategories.Where(pc => pc.ProductId == productoId).ToListAsync();
            var nuevas = categorias.Distinct().ToList();
            _db.ProductCategories.RemoveRange(actuales.Where(a => !nuevas.Contains(a.CategoryId)));
            foreach (var id in nuevas.Where(id => actuales.All(a => a.CategoryId != id)))
                _db.ProductCategories.Add(new ProductCategory { ProductId = productoId, CategoryId = id });
        }
    }
}
