using System.ComponentModel.DataAnnotations;

namespace Proyecto_ecommerce.Dtos
{
    // Solo se reciben estos datos al registrarse: así nadie puede enviar, por ejemplo, su propio rol
    public class RegisterRequest
    {
        [Required, StringLength(50)] public string FirstName { get; set; } = "";
        [Required, StringLength(50)] public string LastName { get; set; } = "";
        [Required, EmailAddress, StringLength(100)] public string Email { get; set; } = "";
        [Required, StringLength(100)] public string Password { get; set; } = "";
    }

    public class ConfirmEmailRequest
    {
        [Required, EmailAddress] public string Email { get; set; } = "";
        [Required, StringLength(6)] public string Code { get; set; } = "";
    }

    public class ProfileRequest
    {
        [Required, StringLength(50)] public string FirstName { get; set; } = "";
        [Required, StringLength(50)] public string LastName { get; set; } = "";
    }

    public class DeleteAccountRequest
    {
        // La persona debe escribir su correo para confirmar que quiere eliminar la cuenta
        [Required] public string ConfirmEmail { get; set; } = "";
    }
}
