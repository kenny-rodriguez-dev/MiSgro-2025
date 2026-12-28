using System.ComponentModel.DataAnnotations;

namespace Proyecto_ecommerce.Dtos
{
    // Datos para crear o editar un producto
    public class ProductRequest
    {
        [Required, StringLength(100)] public string Name { get; set; } = "";
        [StringLength(500)] public string? ShortDescription { get; set; }
        public string? Description { get; set; }
        [Range(0.01, 1_000_000)] public decimal Price { get; set; }
        [Range(0, 1_000_000)] public int Stock { get; set; }
        [Range(0, 100)] public decimal DiscountPercent { get; set; }
        public bool IsDiscountActive { get; set; }
        public string? ImageUrl { get; set; } // Dirección de una imagen en internet
        public IFormFile? File { get; set; }  // O un archivo desde la computadora
    }

    // Datos para crear o editar un cupón
    public class CouponRequest
    {
        [Required, StringLength(30, MinimumLength = 3), RegularExpression("^[A-Za-z0-9-]+$", ErrorMessage = "El código solo puede tener letras, números y guiones.")]
        public string Code { get; set; } = "";
        [Range(1, 90)] public decimal DiscountPercent { get; set; }
        [Range(0, 100000)] public decimal MinSubtotal { get; set; }
        [Range(1, 100000)] public int? MaxUses { get; set; }
        public DateTime? ExpiresAt { get; set; }
        public bool IsActive { get; set; } = true;
    }

    // Datos de una reseña. Llega como formulario porque puede traer una foto
    public class ReviewRequest
    {
        [Range(1, 5)] public int Rating { get; set; }
        [Required, StringLength(1000, MinimumLength = 3)] public string Comment { get; set; } = "";
        public IFormFile? Image { get; set; }
    }
}
