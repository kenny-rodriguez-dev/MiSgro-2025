using System.ComponentModel.DataAnnotations;

namespace Aplicacion.Dtos
{
    // Datos que envía la tienda al terminar una compra
    public class CheckoutRequest
    {
        [StringLength(50)] public string PaymentMethod { get; set; } = "";
        public int UserId { get; set; }
        public string? CouponCode { get; set; }
        public string? PayPalOrderId { get; set; }
        public ShippingInfo? Shipping { get; set; }
        public BillingInfo? Billing { get; set; }
        public ClientInfo? Client { get; set; }
    }

    // Dirección de envío
    public class ShippingInfo
    {
        public string FirstName { get; set; } = "";
        public string LastName { get; set; } = "";
        public string Country { get; set; } = "";
        public string Province { get; set; } = "";
        public string City { get; set; } = "";
        public string PostalCode { get; set; } = "";
        public string AddressLine { get; set; } = "";
    }

    // Datos de facturación
    public class BillingInfo
    {
        public string Country { get; set; } = "";
        public string Region { get; set; } = "";
        public string City { get; set; } = "";
        public string AddressLine1 { get; set; } = "";
        public string? AddressLine2 { get; set; }
    }

    // Datos de quien compra
    public class ClientInfo
    {
        public string FirstName { get; set; } = "";
        public string LastName { get; set; } = "";
        public string? CompanyName { get; set; }
        public string Phone { get; set; } = "";
        public string Email { get; set; } = "";
        public string Identification { get; set; } = "";
        public string? OrderNotes { get; set; }
    }

    // Fecha en que llega el pedido
    public class SendOrderRequest
    {
        [Required, StringLength(50)] public string EstimatedTime { get; set; } = "";
    }

    // Motivo de la cancelación
    public class CancelOrderRequest
    {
        [Required, StringLength(300)] public string CancelReason { get; set; } = "";
    }
}
