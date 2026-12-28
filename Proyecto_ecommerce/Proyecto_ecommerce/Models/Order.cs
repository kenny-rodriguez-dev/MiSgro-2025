namespace Proyecto_ecommerce.Models
{
    public class Order
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public User User { get; set; } = null!;
        public decimal TotalAmount { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();
        public string Status { get; set; } = EstadoPedido.Pendiente;
        public string? ShippingEta { get; set; }  // Por ejemplo "2026-12-30"
        public string? CancelReason { get; set; } // Motivo de la cancelación

        // Desglose tal como estaba el día de la compra. Si después cambia el IVA o el envío, el pedido no se altera.
        // Los pedidos muy antiguos pueden no tenerlo, por eso aceptan null
        public decimal? Subtotal { get; set; }
        public decimal? DiscountAmount { get; set; }
        public decimal? TaxRate { get; set; }
        public decimal? TaxAmount { get; set; }
        public decimal? ExtraTaxTotal { get; set; }
        public string? ExtraTaxesDetail { get; set; } // Lista de impuestos extra en JSON
        public decimal? ShippingCost { get; set; }

        public string? CouponCode { get; set; }
        public string? PaymentMethod { get; set; }    // "Tarjeta", "PayPal" o "Guardado"
        public string? PaymentReference { get; set; } // Número de cobro que devuelve PayPal
    }

    // Únicos estados que puede tener un pedido
    public static class EstadoPedido
    {
        public const string Pendiente = "Pendiente";
        public const string Enviado = "Enviado";
        public const string Cancelado = "Cancelado";
    }
}
