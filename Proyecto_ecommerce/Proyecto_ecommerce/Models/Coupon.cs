namespace Proyecto_ecommerce.Models
{
    // Cupón que descuenta un porcentaje del subtotal
    public class Coupon
    {
        public int Id { get; set; }
        public string Code { get; set; } = null!;       // Siempre en mayúsculas
        public decimal DiscountPercent { get; set; }
        public decimal MinSubtotal { get; set; }        // Compra mínima para poder usarlo
        public int? MaxUses { get; set; }               // null = sin límite
        public int UsedCount { get; set; }
        public DateTime? ExpiresAt { get; set; }        // null = no vence
        public bool IsActive { get; set; } = true;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
