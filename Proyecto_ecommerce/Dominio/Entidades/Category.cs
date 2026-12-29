namespace Dominio.Entidades
{
    // Categoría de productos
    public class Category
    {
        public int Id { get; set; }
        public string Name { get; set; } = null!;

        // Productos que tiene esta categoría
        public virtual ICollection<ProductCategory> ProductCategories { get; set; } = new List<ProductCategory>();
    }
}
