namespace Dominio.Entidades
{
    // Producto de la tienda
    public class Product
    {
        public int Id { get; set; }
        public string Name { get; set; } = null!;
        public string Description { get; set; } = null!;
        public decimal Price { get; set; }
        public string ImageUrl { get; set; } = null!;
        public int Stock { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Descuento de este producto
        public decimal DiscountPercent { get; set; } = 0;
        public bool IsDiscountActive { get; set; } = false;

        // Descripción corta, es opcional
        public string? ShortDescription { get; set; }
    }
}
