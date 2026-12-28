using Proyecto_ecommerce.Models;

namespace Proyecto_ecommerce.Services
{
    // Un impuesto extra ya calculado, para mostrarlo en el resumen
    public record ImpuestoAplicado(string Nombre, bool EsPorcentaje, decimal Valor, decimal Monto);

    // Todas las cifras de una compra
    public record Desglose(
        decimal Subtotal,
        decimal Descuento,
        string? Cupon,
        decimal TasaIva,
        decimal Iva,
        IReadOnlyList<ImpuestoAplicado> ImpuestosExtra,
        decimal TotalImpuestosExtra,
        decimal Envio,
        decimal Total);

    // Aquí están todas las cuentas de la tienda. No usa la base de datos, por eso es fácil de probar
    public static class CalculadoraPedido
    {
        // Redondea a centavos, con el 5 siempre hacia arriba
        private static decimal Centavos(decimal valor) => Math.Round(valor, 2, MidpointRounding.AwayFromZero);

        // Precio de una unidad. El descuento global de la tienda va antes que el del producto: no se suman
        public static decimal PrecioFinal(Product producto, decimal descuentoGlobal)
        {
            var porcentaje = descuentoGlobal > 0 ? descuentoGlobal
                : producto.IsDiscountActive ? producto.DiscountPercent
                : 0;
            return Math.Max(0, Centavos(producto.Price * (1 - porcentaje / 100m)));
        }

        // Suma los productos, resta el cupón y agrega IVA, impuestos extra y envío
        public static Desglose Calcular(IEnumerable<(decimal Precio, int Cantidad)> lineas, Setting ajustes, IEnumerable<ExtraTax> extras, Coupon? cupon = null)
        {
            var subtotal = lineas.Sum(l => l.Precio * l.Cantidad);
            var descuento = cupon == null ? 0 : Centavos(subtotal * cupon.DiscountPercent / 100m);
            // Los impuestos se cobran sobre lo que queda después del descuento
            var baseImponible = subtotal - descuento;
            var iva = Centavos(baseImponible * ajustes.TaxRate / 100m);

            var detalle = extras
                .Where(e => e.IsActive)
                .Select(e => new ImpuestoAplicado(e.Name, e.IsPercentage, e.Value, e.IsPercentage ? Centavos(baseImponible * e.Value / 100m) : e.Value))
                .ToList();
            var totalExtras = detalle.Sum(e => e.Monto);

            return new Desglose(subtotal, descuento, cupon?.Code, ajustes.TaxRate, iva, detalle, totalExtras, ajustes.ShippingCost,
                baseImponible + iva + totalExtras + ajustes.ShippingCost);
        }

        // Dice por qué no se puede usar un cupón, o null si se puede usar
        public static string? MotivoCuponInvalido(Coupon? cupon, decimal subtotal, DateTime ahoraUtc)
        {
            if (cupon == null || !cupon.IsActive) return "Ese cupón no existe o no está activo.";
            if (cupon.ExpiresAt.HasValue && cupon.ExpiresAt.Value <= ahoraUtc) return "Ese cupón ya venció.";
            if (cupon.MaxUses.HasValue && cupon.UsedCount >= cupon.MaxUses.Value) return "Ese cupón ya se usó el máximo de veces.";
            if (subtotal < cupon.MinSubtotal) return $"Ese cupón es para compras desde ${cupon.MinSubtotal:F2}.";
            return null;
        }
    }
}
