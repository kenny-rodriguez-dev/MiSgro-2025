using System.ComponentModel.DataAnnotations;

namespace Aplicacion.Dtos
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

    public class LoginRequest
    {
        public string Email { get; set; } = "";
        public string Password { get; set; } = "";
    }

    public class EmailRequest
    {
        public string Email { get; set; } = "";
    }

    public class VerifyCodeRequest
    {
        public string Email { get; set; } = "";
        public string Code { get; set; } = "";
    }

    public class SetPasswordRequest
    {
        public string Email { get; set; } = "";
        public string Code { get; set; } = ""; // Código que llegó al correo
        public string NewPassword { get; set; } = "";
    }

    public class ChangePasswordRequest
    {
        public int UserId { get; set; }
        public string OldPassword { get; set; } = "";
        public string NewPassword { get; set; } = "";
        public string ConfirmPassword { get; set; } = "";
    }

    public class RoleUpdateRequest
    {
        public string NewRole { get; set; } = null!;
    }
}
