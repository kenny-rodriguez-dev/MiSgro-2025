using Aplicacion.Dtos;
using Dominio.Entidades;

namespace Aplicacion.Puertos.Salida
{
    // Lo que los casos de uso necesitan de la base de datos. Aquí solo se dice qué se necesita;
    // cómo se hace está en Infraestructura/Repositorios

    // Guarda juntos los cambios hechos en varios repositorios
    public interface IUnidadDeTrabajo
    {
        Task GuardarAsync();
        // Todo lo que pase dentro se guarda completo o no se guarda nada
        Task<T> EnTransaccionAsync<T>(Func<Task<T>> trabajo);
    }

    // Usuarios y códigos para cambiar la contraseña
    public interface IRepositorioUsuarios
    {
        Task<User?> ObtenerAsync(int id);
        Task<User?> PorCorreoAsync(string correo);
        Task<List<User>> ListarAsync(); // Sin las cuentas eliminadas
        Task<Dictionary<int, string>> CorreosAsync();
        void Agregar(User usuario);

        Task<PasswordResetCode?> CodigoAsync(string correo);
        void Agregar(PasswordResetCode codigo);
        void Quitar(PasswordResetCode codigo);

        // Para eliminar una cuenta
        Task BorrarDatosPersonalesAsync(int id, string correo);
        Task BorrarAsync(int id);
        Task DejarAnonimoAsync(int id);
    }

    // Direcciones, métodos de pago, facturación y datos de cliente. Como los cuatro se guardan igual, comparten repositorio
    public interface IRepositorioDatosDeCliente
    {
        Task<List<T>> ListarAsync<T>(int userId) where T : class, IDatoDeCliente;
        Task<List<T>> ListarTodosAsync<T>() where T : class, IDatoDeCliente;
        Task<T?> ObtenerAsync<T>(int userId, int id) where T : class, IDatoDeCliente;
        void Agregar<T>(T dato) where T : class, IDatoDeCliente;
        void Quitar<T>(T dato) where T : class, IDatoDeCliente;
    }

    // Productos y sus imágenes
    public interface IRepositorioProductos
    {
        Task<List<Product>> ListarAsync();
        Task<List<Product>> BuscarAsync(string texto);
        Task<List<Product>> DeCategoriaAsync(int categoriaId);
        Task<List<ProductoAgotandoseDto>> ConStockHastaAsync(int cantidad);
        Task<List<ProductoVendidoDto>> MasVendidosAsync(int cuantos);
        Task<Product?> ObtenerAsync(int id);
        void Agregar(Product producto);
        void Quitar(Product producto);

        // Restan o suman stock directamente en la base. Reservar devuelve false si no alcanza
        Task<bool> ReservarStockAsync(int productoId, int cantidad);
        Task DevolverStockAsync(int productoId, int cantidad);

        Task<List<ProductImage>> ImagenesAsync(int productoId);
        Task<ProductImage?> ImagenAsync(int productoId, int imagenId);
        void Agregar(IEnumerable<ProductImage> imagenes);
        void Quitar(ProductImage imagen);
    }

    // Categorías y qué productos tiene cada una
    public interface IRepositorioCategorias
    {
        Task<List<Category>> ListarAsync();
        Task<Category?> ObtenerAsync(int id);
        void Agregar(Category categoria);
        Task BorrarAsync(Category categoria);

        Task<List<ProductCategory>> AsignacionesAsync();
        Task<List<int>> DeProductoAsync(int productoId);
        Task ReemplazarDeProductoAsync(int productoId, IEnumerable<int> categorias);
    }

    // Carrito y favoritos
    public interface IRepositorioCarrito
    {
        Task<List<(Product Producto, int Cantidad)>> ConProductosAsync(int userId);
        Task<CartItem?> ObtenerAsync(int userId, int productoId);
        void Agregar(CartItem item);
        void Quitar(CartItem item);
        Task VaciarAsync(int userId);

        Task<List<Product>> FavoritosAsync(int userId);
        Task<WishListItem?> FavoritoAsync(int userId, int productoId);
        void Agregar(WishListItem favorito);
        void Quitar(WishListItem favorito);
    }

    // Pedidos
    public interface IRepositorioPedidos
    {
        Task<List<Order>> ListarAsync(int? userId = null); // Sin userId trae los de todos
        Task<Order?> ObtenerAsync(int id);
        Task<Order?> ObtenerConUsuarioAsync(int id);
        Task<List<LineaDePedidoDto>> LineasAsync(int id);
        Task<EntregasDto> EntregasAsync(IReadOnlyCollection<int>? pedidos = null); // null trae las de todos los pedidos
        void Agregar(Order pedido);
        void Agregar(OrderShipping? envio, OrderBilling? factura, OrderClient? cliente);

        // Cambian el pedido solo si sigue pendiente. Devuelven false si alguien ya lo procesó
        Task<bool> MarcarEnviadoAsync(int id, string llegada);
        Task<bool> MarcarCanceladoAsync(int id, string motivo);

        Task<bool> TienePendientesAsync(int userId);
        Task<bool> TienePedidosAsync(int userId);
        Task<bool> ComproAsync(int userId, int productoId); // Los cancelados no cuentan
    }

    // Opiniones
    public interface IRepositorioOpiniones
    {
        Task<List<ResumenDeOpinionesDto>> ResumenAsync();
        Task<List<(Review Opinion, string Nombre, string Apellido)>> DeProductoAsync(int productoId);
        Task<bool> YaOpinoAsync(int userId, int productoId);
        Task<List<string>> FotosDeAsync(int userId);
        Task<Review?> ObtenerAsync(int id);
        void Agregar(Review opinion);
        void Quitar(Review opinion);
    }

    // Cupones
    public interface IRepositorioCupones
    {
        Task<List<Coupon>> ListarAsync();
        Task<Coupon?> ObtenerAsync(int id);
        Task<Coupon?> PorCodigoAsync(string codigo);
        Task<bool> UsarAsync(int id); // false si ya se usó el máximo de veces
        void Agregar(Coupon cupon);
        void Quitar(Coupon cupon);
    }

    // IVA, envío, descuento global e impuestos extra
    public interface IRepositorioAjustes
    {
        Task<Setting?> ObtenerAsync();
        void Agregar(Setting ajustes);

        Task<List<ExtraTax>> ImpuestosAsync();
        Task<ExtraTax?> ImpuestoAsync(int id);
        void Agregar(ExtraTax impuesto);
        void Quitar(ExtraTax impuesto);
    }
}
