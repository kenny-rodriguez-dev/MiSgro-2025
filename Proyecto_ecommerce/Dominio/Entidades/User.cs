namespace Dominio.Entidades
{
    // Persona con una cuenta en la tienda
    public class User
    {
        public int Id { get; set; }

        public string FirstName { get; set; } = null!;
        public string LastName { get; set; } = null!;
        public string Email { get; set; } = null!;
        public string PasswordHash { get; set; } = null!;
        public string Role { get; set; } = "User";
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        // Cuándo cambió la contraseña por última vez
        public DateTime? LastPasswordChange { get; set; } = null;

        // Cómo la cambió: "LocalReset" es con el código del correo
        // y "AccountChange" es desde su cuenta
        public string? LastPasswordChangeMethod { get; set; } = null;

        // Confirmación del correo: hasta que no se confirma, la cuenta no puede iniciar sesión
        public bool EmailConfirmed { get; set; } = false;
        public string? ConfirmationCodeHash { get; set; }        // El código se guarda cifrado, igual que la contraseña
        public DateTime? ConfirmationExpiresAt { get; set; }
        public int ConfirmationAttempts { get; set; } = 0;

        // Fecha en que la persona eliminó su cuenta. Sus pedidos se conservan, pero sin datos personales
        public DateTime? DeletedAt { get; set; }

        public const int MinutosConfirmacion = 15;
        public const int IntentosConfirmacion = 5;

        // Guarda un código nuevo para confirmar el correo
        public void PedirConfirmacion(string codigoCifrado, DateTime ahora)
        {
            ConfirmationCodeHash = codigoCifrado;
            ConfirmationExpiresAt = ahora.AddMinutes(MinutosConfirmacion);
            ConfirmationAttempts = 0;
        }

        public bool CodigoVencido(DateTime ahora) => ConfirmationExpiresAt < ahora || ConfirmationAttempts >= IntentosConfirmacion;

        public void ConfirmarCorreo()
        {
            EmailConfirmed = true;
            ConfirmationCodeHash = null;
            ConfirmationExpiresAt = null;
        }

        public void CambiarContrasena(string contrasenaCifrada, string metodo, DateTime ahora)
        {
            PasswordHash = contrasenaCifrada;
            LastPasswordChange = ahora;
            LastPasswordChangeMethod = metodo;
        }
    }
}
