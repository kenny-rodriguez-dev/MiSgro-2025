namespace Dominio.Entidades
{
    // Método de pago guardado
    public class PaymentMethod : IDatoDeCliente
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public string Type { get; set; } = null!; // "Tarjeta" o "PayPal"
        public string MaskedData { get; set; } = null!;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
