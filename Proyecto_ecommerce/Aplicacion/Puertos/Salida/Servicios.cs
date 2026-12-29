using Aplicacion.Dtos;
using Dominio.Entidades;

namespace Aplicacion.Puertos.Salida
{
    // Envía los correos de la tienda. Las pruebas usan uno falso que no envía nada
    public interface IEmailService
    {
        // true si hay una cuenta de correo configurada
        bool Configurado { get; }
        Task SendEmailAsync(string to, string subject, string body);
    }

    // Pago con PayPal. Las pruebas usan uno falso
    public interface IPayPalService
    {
        // Clave pública que necesita el botón de PayPal, o null si no está configurado
        string? ClientId { get; }
        Task<string> CrearOrdenAsync(decimal total);
        // Cobra la orden y devuelve el número de cobro. Falla si el monto no es el esperado
        Task<string> CobrarAsync(string ordenId, decimal totalEsperado);
    }

    // Cambia el código que envían Google o Facebook por los datos de la persona
    public interface IProveedoresExternos
    {
        Task<PerfilExterno?> ConsultarAsync(string proveedor, string codigo);
    }

    // Crea el token que identifica a la persona después de iniciar sesión
    public interface IGeneradorDeTokens
    {
        string Crear(User usuario);
    }

    // Cifra las contraseñas y las compara
    public interface IProtectorDeClaves
    {
        string Proteger(string clave);
        bool Coincide(string clave, string cifrada);
    }

    // Guarda y borra las imágenes que se suben a la tienda
    public interface IAlmacenDeImagenes
    {
        Task<string> GuardarAsync(ArchivoSubido archivo);     // Imagen de un producto. Devuelve su dirección
        Task<string> GuardarFotoAsync(ArchivoSubido archivo); // Foto de una opinión. Es más estricta, porque la sube cualquier cliente
        void Borrar(string direccion);
    }
}
