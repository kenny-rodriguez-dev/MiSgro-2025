using System.ComponentModel.DataAnnotations;
using Aplicacion.Dtos;
using Proyecto_ecommerce.Controllers;

namespace Proyecto_ecommerce.Formularios
{
    // Datos para crear o editar un producto. Llega como formulario porque puede traer el archivo de la imagen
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

        public DatosDeProducto ADatos() => new(Name, ShortDescription, Description, Price, Stock, DiscountPercent, IsDiscountActive, ImageUrl, File?.AArchivo());
    }

    // Datos de una reseña. Llega como formulario porque puede traer una foto
    public class ReviewRequest
    {
        [Range(1, 5)] public int Rating { get; set; }
        [Required, StringLength(1000, MinimumLength = 3)] public string Comment { get; set; } = "";
        public IFormFile? Image { get; set; }
    }
}
