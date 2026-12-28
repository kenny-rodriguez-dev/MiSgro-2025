namespace Proyecto_ecommerce.Models
{
    // Opinión de un cliente sobre un producto que compró
    public class Review
    {
        public int Id { get; set; }
        public int ProductId { get; set; }
        public int UserId { get; set; }
        public int Rating { get; set; }          // De 1 a 5 estrellas
        public string Comment { get; set; } = "";
        public string? ImageUrl { get; set; }    // Foto opcional
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
