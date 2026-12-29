namespace Dominio.Entidades
{
    // Producto en el carrito
    public class CartItem
    {
        public int UserId { get; set; }
        public int ProductId { get; set; }
        public int Quantity { get; set; }
    }
}
