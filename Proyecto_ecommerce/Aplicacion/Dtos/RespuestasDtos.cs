using Dominio.Entidades;

namespace Aplicacion.Dtos
{
    // Quien hace la petición. Sale del token, así nadie puede hacerse pasar por otro
    public record Persona(int Id, string Rol)
    {
        public bool EsPersonal => Rol is "Admin" or "Supervisor";
    }

    // Un archivo que llega a la tienda, sin importar de dónde venga
    public record ArchivoSubido(string Nombre, long Tamano, Stream Contenido);

    // Datos básicos que devuelven Google y Facebook
    public record PerfilExterno(string Correo, string Nombre, string Apellido)
    {
        // Final de correo que se usa cuando Facebook no comparte el correo real
        public const string DominioSinCorreo = "@facebook-placeholder.com";
    }

    public record DatosDeSesion(int Id, string FirstName, string LastName, string Email, string Role);

    // Resultado de iniciar sesión. Si no se pudo entrar, Message explica por qué
    public record ResultadoDeEntrada(bool Success, string? Token = null, DatosDeSesion? UserData = null, string? Message = null, bool NeedsConfirmation = false);

    public record PerfilDto(string FirstName, string LastName, string Email, DateTime CreatedAt, bool TieneContrasena);

    public record UsuarioDto(int Id, string FirstName, string LastName, string Email, string Role, DateTime CreatedAt);

    public record ItemDeCarritoDto(int ProductId, string Name, string Description, decimal Price, string ImageUrl, int Stock, decimal DiscountPercent, bool IsDiscountActive, int Quantity);

    public record ProductoAgotandoseDto(int Id, string Name, string ImageUrl, int Stock);

    public record ProductoVendidoDto(int Id, string Name, int Sold);

    // Un pedido con los datos de entrega que se copiaron el día de la compra
    public record PedidoCompletoDto(Order Order, OrderShipping? Shipping, OrderBilling? Billing, OrderClient? Client);

    public record LineaDePedidoDto(int Id, int ProductId, string Name, string ImageUrl, decimal Price, int Quantity);

    public record EntregasDto(List<OrderShipping> Shippings, List<OrderBilling> Billings, List<OrderClient> Clients);

    public record ResumenDeOpinionesDto(int ProductId, double Average, int Count);

    public record OpinionDto(int Id, int Rating, string Comment, string? ImageUrl, DateTime CreatedAt, string Author, bool IsMine);

    public record OpinionesDeProductoDto(List<OpinionDto> Reviews, bool CanReview);
}
