using System.ComponentModel.DataAnnotations;

namespace Dominio.Entidades
{
    // Código para cambiar la contraseña
    public class PasswordResetCode
    {
        [Key]
        public string Email { get; set; } = null!;
        public string Code { get; set; } = null!;
        public DateTime ExpiresAt { get; set; }
        public int AttemptCount { get; set; }
        public DateTime? BlockedUntil { get; set; } // null si no está bloqueado

        private const int MaximoIntentos = 5;
        private const int MinutosDeBloqueo = 2;

        public bool EstaBloqueado(DateTime ahora) => BlockedUntil > ahora;
        public bool Vencio(DateTime ahora) => ahora > ExpiresAt;
        public int IntentosRestantes => MaximoIntentos - AttemptCount;

        // Cuenta un código equivocado. Al quinto, bloquea por dos minutos
        public void RegistrarFallo(DateTime ahora)
        {
            AttemptCount++;
            if (AttemptCount >= MaximoIntentos) BlockedUntil = ahora.AddMinutes(MinutosDeBloqueo);
        }
    }
}
