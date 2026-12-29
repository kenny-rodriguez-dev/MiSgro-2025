namespace Dominio.Entidades
{
    // Ajustes de la tienda
    public class Setting
    {
        public int Id { get; set; }
        public decimal TaxRate { get; set; } = 12;
        public decimal ShippingCost { get; set; } = 0;

        // Descuento para toda la tienda
        public decimal GlobalDiscountPercent { get; set; } = 0;
    }
}
