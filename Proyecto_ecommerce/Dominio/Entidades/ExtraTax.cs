namespace Dominio.Entidades
{
    // Impuesto extra que se suma a la compra
    public class ExtraTax
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public bool IsPercentage { get; set; } = true; // true es un porcentaje, false es un monto fijo
        public decimal Value { get; set; } = 0;
        public bool IsActive { get; set; } = false;
    }
}
