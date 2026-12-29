using Aplicacion.Dtos;
using Aplicacion.Puertos.Entrada;
using Aplicacion.Puertos.Salida;
using Dominio.Entidades;
using Dominio.Reglas;

namespace Aplicacion.CasosDeUso
{
    // Productos y sus imágenes
    public class Catalogo : ICatalogo
    {
        // Con esta cantidad o menos, se avisa que el producto se está agotando
        private const int StockBajo = 5;
        private const int CuantosMasVendidos = 3;
        private const int MaximoImagenes = 20;

        private readonly IRepositorioProductos _productos;
        private readonly IAlmacenDeImagenes _imagenes;
        private readonly IUnidadDeTrabajo _trabajo;

        public Catalogo(IRepositorioProductos productos, IAlmacenDeImagenes imagenes, IUnidadDeTrabajo trabajo)
        {
            _productos = productos;
            _imagenes = imagenes;
            _trabajo = trabajo;
        }

        public Task<List<Product>> ProductosAsync() => _productos.ListarAsync();

        // Busca productos por texto
        public async Task<List<Product>> BuscarAsync(string? texto) =>
            string.IsNullOrWhiteSpace(texto) ? new List<Product>() : await _productos.BuscarAsync(texto);

        public async Task<Product> ProductoAsync(int id) =>
            await _productos.ObtenerAsync(id) ?? throw ReglaDeNegocioException.NoEncontrado("Producto no encontrado.");

        // Crea un producto
        public async Task<Product> CrearAsync(DatosDeProducto datos)
        {
            RevisarImagen(datos);
            if (datos.Imagen == null && string.IsNullOrWhiteSpace(datos.ImageUrl))
                throw new ReglaDeNegocioException("Agrega una imagen, por dirección o por archivo.");

            var producto = new Product { CreatedAt = DateTime.UtcNow };
            await CopiarAsync(datos, producto);
            _productos.Agregar(producto);
            await _trabajo.GuardarAsync();
            return producto;
        }

        // Edita un producto
        public async Task EditarAsync(int id, DatosDeProducto datos)
        {
            var producto = await ProductoAsync(id);
            RevisarImagen(datos);
            await CopiarAsync(datos, producto);
            await _trabajo.GuardarAsync();
        }

        // Borra un producto y su imagen
        public async Task BorrarAsync(int id)
        {
            var producto = await ProductoAsync(id);
            if (!string.IsNullOrEmpty(producto.ImageUrl)) _imagenes.Borrar(producto.ImageUrl);
            _productos.Quitar(producto);
            await _trabajo.GuardarAsync();
        }

        public async Task BorrarImagenPrincipalAsync(int id)
        {
            var producto = await ProductoAsync(id);
            if (!string.IsNullOrEmpty(producto.ImageUrl)) _imagenes.Borrar(producto.ImageUrl);
            producto.ImageUrl = "";
            await _trabajo.GuardarAsync();
        }

        // Productos con pocas unidades
        public Task<List<ProductoAgotandoseDto>> AgotandoseAsync() => _productos.ConStockHastaAsync(StockBajo);

        public Task<List<ProductoVendidoDto>> MasVendidosAsync() => _productos.MasVendidosAsync(CuantosMasVendidos);

        // Revisa que el archivo sea una imagen
        private static void RevisarImagen(DatosDeProducto datos)
        {
            if (datos.Imagen == null) return;
            if (!string.IsNullOrWhiteSpace(datos.ImageUrl)) throw new ReglaDeNegocioException("Usa una dirección o un archivo, no los dos.");
            ImagenesPermitidas.Revisar(datos.Imagen.Nombre);
        }

        // Pasa los datos del formulario al producto. Si no llega una imagen nueva, conserva la que tenía
        private async Task CopiarAsync(DatosDeProducto datos, Product producto)
        {
            producto.Name = datos.Name.Trim();
            producto.ShortDescription = datos.ShortDescription;
            producto.Description = datos.Description ?? "";
            producto.Price = datos.Price;
            producto.Stock = datos.Stock;
            producto.DiscountPercent = datos.DiscountPercent;
            producto.IsDiscountActive = datos.IsDiscountActive;

            var anterior = producto.ImageUrl;
            if (datos.Imagen != null) producto.ImageUrl = await _imagenes.GuardarAsync(datos.Imagen);
            else if (!string.IsNullOrWhiteSpace(datos.ImageUrl)) producto.ImageUrl = datos.ImageUrl.Trim();

            // Borra del servidor la imagen que ya no se usa
            if (!string.IsNullOrEmpty(anterior) && anterior != producto.ImageUrl) _imagenes.Borrar(anterior);
        }

        // MÁS IMÁGENES DEL PRODUCTO -----------------------

        public Task<List<ProductImage>> ImagenesAsync(int productoId) => _productos.ImagenesAsync(productoId);

        // Agrega más imágenes al producto
        public async Task AgregarImagenesAsync(int productoId, IReadOnlyList<ArchivoSubido> archivos, IReadOnlyList<string?> direcciones)
        {
            await ProductoAsync(productoId);
            var espacio = MaximoImagenes - (await _productos.ImagenesAsync(productoId)).Count;
            if (espacio <= 0) throw new ReglaDeNegocioException("Este producto ya tiene 20 imágenes, no se pueden agregar más.");
            foreach (var archivo in archivos) ImagenesPermitidas.Revisar(archivo.Nombre);

            var nuevas = new List<ProductImage>();
            foreach (var archivo in archivos.Where(a => a.Tamano > 0).Take(espacio))
                nuevas.Add(new ProductImage { ProductId = productoId, ImageUrl = await _imagenes.GuardarAsync(archivo) });
            foreach (var direccion in direcciones.Where(d => Uri.TryCreate(d, UriKind.Absolute, out _)).Take(espacio - nuevas.Count))
                nuevas.Add(new ProductImage { ProductId = productoId, ImageUrl = direccion! });
            if (nuevas.Count == 0) throw new ReglaDeNegocioException("No se agregaron archivos ni URLs válidos.");

            _productos.Agregar(nuevas);
            await _trabajo.GuardarAsync();
        }

        public async Task BorrarImagenAsync(int productoId, int imagenId)
        {
            var imagen = await _productos.ImagenAsync(productoId, imagenId)
                ?? throw ReglaDeNegocioException.NoEncontrado("No se encontró esa imagen asociada al producto.");
            _imagenes.Borrar(imagen.ImageUrl);
            _productos.Quitar(imagen);
            await _trabajo.GuardarAsync();
        }
    }
}
