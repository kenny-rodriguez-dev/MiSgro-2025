using System.ComponentModel.DataAnnotations;

namespace Aplicacion.Dtos
{
    // Datos de un producto. La imagen llega como dirección o como archivo
    public record DatosDeProducto(string Name, string? ShortDescription, string? Description, decimal Price, int Stock, decimal DiscountPercent, bool IsDiscountActive, string? ImageUrl, ArchivoSubido? Imagen);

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

    // Categorías que se le asignan a un producto
    public class AssignCategoryRequest
    {
        public List<int> CategoryIds { get; set; } = new List<int>();
    }
}
