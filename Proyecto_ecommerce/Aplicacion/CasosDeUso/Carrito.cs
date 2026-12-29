using Aplicacion.Dtos;
using Aplicacion.Puertos.Entrada;
using Aplicacion.Puertos.Salida;
using Dominio.Entidades;
using Dominio.Reglas;

namespace Aplicacion.CasosDeUso
{
    // Carrito y favoritos
    public class Carrito : ICarrito
    {
        private readonly IRepositorioCarrito _carrito;
        private readonly IRepositorioProductos _productos;
        private readonly IUnidadDeTrabajo _trabajo;

        public Carrito(IRepositorioCarrito carrito, IRepositorioProductos productos, IUnidadDeTrabajo trabajo)
        {
            _carrito = carrito;
            _productos = productos;
            _trabajo = trabajo;
        }

        // Productos del carrito
        public async Task<List<ItemDeCarritoDto>> VerAsync(int userId) =>
            (await _carrito.ConProductosAsync(userId)).Select(i => new ItemDeCarritoDto(
                i.Producto.Id, i.Producto.Name, i.Producto.Description, i.Producto.Price, i.Producto.ImageUrl, i.Producto.Stock,
                i.Producto.DiscountPercent, i.Producto.IsDiscountActive, i.Cantidad)).ToList();

        public async Task AgregarAsync(int userId, int productoId, int cantidad)
        {
            RevisarCantidad(cantidad);
            var producto = await _productos.ObtenerAsync(productoId) ?? throw ReglaDeNegocioException.NoEncontrado("Producto no encontrado.");
            var item = await _carrito.ObtenerAsync(userId, productoId);
            // No se puede llevar más de lo que hay
            RevisarStock((item?.Quantity ?? 0) + cantidad, producto);

            if (item == null) _carrito.Agregar(new CartItem { UserId = userId, ProductId = productoId, Quantity = cantidad });
            else item.Quantity += cantidad;
            await _trabajo.GuardarAsync();
        }

        // Cambia la cantidad de un producto
        public async Task CambiarCantidadAsync(int userId, int productoId, int cantidad)
        {
            RevisarCantidad(cantidad);
            var item = await ObtenerAsync(userId, productoId);
            RevisarStock(cantidad, await _productos.ObtenerAsync(productoId));
            item.Quantity = cantidad;
            await _trabajo.GuardarAsync();
        }

        // Quita un producto
        public async Task QuitarAsync(int userId, int productoId)
        {
            _carrito.Quitar(await ObtenerAsync(userId, productoId));
            await _trabajo.GuardarAsync();
        }

        private async Task<CartItem> ObtenerAsync(int userId, int productoId) =>
            await _carrito.ObtenerAsync(userId, productoId) ?? throw ReglaDeNegocioException.NoEncontrado("No existe en el carrito.");

        private static void RevisarCantidad(int cantidad)
        {
            if (cantidad < 1) throw new ReglaDeNegocioException("La cantidad debe ser al menos 1.");
        }

        // Revisa que haya suficientes unidades
        private static void RevisarStock(int cantidad, Product? producto)
        {
            var stock = producto?.Stock ?? 0;
            if (cantidad > stock) throw new ReglaDeNegocioException($"Solo quedan {stock} unidades.");
        }

        // FAVORITOS ---------------------------------------

        public Task<List<Product>> FavoritosAsync(int userId) => _carrito.FavoritosAsync(userId);

        // Agrega un favorito, si no estaba ya
        public async Task AgregarFavoritoAsync(int userId, int productoId)
        {
            if (await _carrito.FavoritoAsync(userId, productoId) != null) throw new ReglaDeNegocioException("Ya existe en wishlist.");
            _carrito.Agregar(new WishListItem { UserId = userId, ProductId = productoId });
            await _trabajo.GuardarAsync();
        }

        public async Task QuitarFavoritoAsync(int userId, int productoId)
        {
            var favorito = await _carrito.FavoritoAsync(userId, productoId) ?? throw ReglaDeNegocioException.NoEncontrado("No existe en wishlist.");
            _carrito.Quitar(favorito);
            await _trabajo.GuardarAsync();
        }
    }
}
