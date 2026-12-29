using Aplicacion.Dtos;
using Dominio.Entidades;
using Dominio.Reglas;

namespace Aplicacion.Puertos.Entrada
{
    // Todo lo que se puede hacer con la tienda. Los controladores solo conocen estas interfaces

    public interface IAutenticacion
    {
        Task<bool> RegistrarAsync(RegisterRequest datos); // true si falta confirmar el correo
        Task ConfirmarCorreoAsync(ConfirmEmailRequest datos);
        Task ReenviarCodigoAsync(string correo);
        Task<ResultadoDeEntrada> EntrarAsync(LoginRequest datos);
        Task<ResultadoDeEntrada> EntrarConProveedorAsync(string proveedor, string? codigo);
        Task<string?> RolVigenteAsync(int userId); // null si la cuenta ya no existe

        Task PedirCodigoDeContrasenaAsync(string correo);
        Task VerificarCodigoDeContrasenaAsync(VerifyCodeRequest datos);
        Task CambiarContrasenaConCodigoAsync(SetPasswordRequest datos);
        Task CambiarContrasenaAsync(ChangePasswordRequest datos);
    }

    // Cuenta de la persona
    public interface ICuenta
    {
        Task<PerfilDto> PerfilAsync(int userId);
        Task EditarAsync(int userId, ProfileRequest datos);
        Task EliminarAsync(int userId, string correoEscrito);

        // T puede ser ShippingAddress, PaymentMethod, BillingDetail o ClientData
        Task<List<T>> ListarAsync<T>(int userId) where T : class, IDatoDeCliente;
        Task GuardarAsync<T>(int userId, T dato, string mensajeSiHayMuchos) where T : class, IDatoDeCliente;
        Task BorrarAsync<T>(int userId, int id, string mensajeSiNoExiste) where T : class, IDatoDeCliente;
    }

    // Productos
    public interface ICatalogo
    {
        Task<List<Product>> ProductosAsync();
        Task<List<Product>> BuscarAsync(string? texto);
        Task<Product> ProductoAsync(int id);
        Task<Product> CrearAsync(DatosDeProducto datos);
        Task EditarAsync(int id, DatosDeProducto datos);
        Task BorrarAsync(int id);
        Task BorrarImagenPrincipalAsync(int id);
        Task<List<ProductoAgotandoseDto>> AgotandoseAsync();
        Task<List<ProductoVendidoDto>> MasVendidosAsync();

        Task<List<ProductImage>> ImagenesAsync(int productoId);
        Task AgregarImagenesAsync(int productoId, IReadOnlyList<ArchivoSubido> archivos, IReadOnlyList<string?> direcciones);
        Task BorrarImagenAsync(int productoId, int imagenId);
    }

    // Categorías
    public interface ICategorias
    {
        Task<List<Category>> ListarAsync();
        Task<List<Product>> ProductosAsync(int categoriaId);
        Task<List<int>> DeProductoAsync(int productoId);
        Task<List<ProductCategory>> AsignacionesAsync();
        Task<Category> CrearAsync(string? nombre);
        Task EditarAsync(int id, string? nombre);
        Task BorrarAsync(int id);
        Task AsignarAsync(int productoId, IReadOnlyCollection<int> categorias);
    }

    // Carrito y favoritos
    public interface ICarrito
    {
        Task<List<ItemDeCarritoDto>> VerAsync(int userId);
        Task AgregarAsync(int userId, int productoId, int cantidad);
        Task CambiarCantidadAsync(int userId, int productoId, int cantidad);
        Task QuitarAsync(int userId, int productoId);

        Task<List<Product>> FavoritosAsync(int userId);
        Task AgregarFavoritoAsync(int userId, int productoId);
        Task QuitarFavoritoAsync(int userId, int productoId);
    }

    // Pedidos
    public interface IPedidos
    {
        Task<Desglose> CotizarAsync(int userId, string? cupon);
        string? ClavePublicaDePayPal { get; } // null si PayPal no está configurado
        Task<string> CrearOrdenDePayPalAsync(int userId, string? cupon);
        Task<int> ComprarAsync(Persona quien, CheckoutRequest datos, string urlApi); // Devuelve el número del pedido

        Task<List<Order>> TodosAsync();
        Task<List<PedidoCompletoDto>> DeUsuarioAsync(int userId);
        Task<PedidoCompletoDto> VerAsync(Persona quien, int id);
        Task<List<LineaDePedidoDto>> LineasAsync(Persona quien, int id);
        Task EnviarAsync(Persona quien, int id, string llegada);
        Task CancelarAsync(Persona quien, int id, string motivo);
    }

    // Opiniones
    public interface IOpiniones
    {
        Task<List<ResumenDeOpinionesDto>> ResumenAsync();
        Task<OpinionesDeProductoDto> DeProductoAsync(int productoId, int? quien);
        Task PublicarAsync(int quien, int productoId, int estrellas, string comentario, ArchivoSubido? foto);
        Task BorrarAsync(Persona quien, int id);
    }

    // Cupones
    public interface ICupones
    {
        Task<List<Coupon>> ListarAsync();
        Task<Coupon> CrearAsync(CouponRequest datos);
        Task<Coupon> EditarAsync(int id, CouponRequest datos);
        Task BorrarAsync(int id);
    }

    // IVA, envío, descuento e impuestos extra
    public interface IAjustes
    {
        Task<Setting> VerAsync();
        Task<Setting> CambiarAsync(Setting nuevos);
        Task<List<ExtraTax>> ImpuestosAsync();
        Task<ExtraTax> CrearImpuestoAsync(ExtraTax impuesto);
        Task<ExtraTax> EditarImpuestoAsync(int id, ExtraTax datos);
        Task BorrarImpuestoAsync(int id);
    }

    // Pantallas del personal de la tienda
    public interface IAdministracion
    {
        Task<List<UsuarioDto>> UsuariosAsync(Persona quien);
        Task<User> CambiarRolAsync(Persona quien, int userId, string rol);
        Task<EntregasDto> EntregasAsync(Persona quien);
        Task<List<T>> DatosDeClientesAsync<T>(Persona quien) where T : class, IDatoDeCliente;
    }

    // Dice qué datos se pueden mostrar en la demo
    public interface IPrivacidadDemo
    {
        Task<bool> PuedeVerAsync(Persona quien, int userId);
    }
}
