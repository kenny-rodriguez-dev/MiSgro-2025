using Dominio.Entidades;
using Dominio.Reglas;
using Infraestructura.Servicios;

namespace Proyecto_ecommerce.Pruebas
{
    // Pruebas de las cuentas de la tienda. No necesitan base de datos
    public class CalculadoraPedidoPruebas
    {
        private static readonly Setting Ajustes = new() { TaxRate = 15, ShippingCost = 3.50m };

        [Theory]
        [InlineData(100, 0, false, 0, 100)]    // Sin descuentos
        [InlineData(100, 20, true, 0, 80)]     // Descuento del producto
        [InlineData(100, 20, false, 0, 100)]   // Descuento del producto apagado
        [InlineData(100, 20, true, 10, 90)]    // El global reemplaza al del producto: no se suman
        [InlineData(49.90, 15, true, 0, 42.42)] // 42.415 se redondea hacia arriba
        public void PrecioFinal_aplica_un_solo_descuento(decimal precio, decimal descuento, bool activo, decimal global, decimal esperado)
        {
            var producto = new Product { Price = precio, DiscountPercent = descuento, IsDiscountActive = activo };
            Assert.Equal(esperado, CalculadoraPedido.PrecioFinal(producto, global));
        }

        [Fact]
        public void Calcular_suma_iva_impuestos_extra_y_envio()
        {
            var extras = new[]
            {
                new ExtraTax { Name = "Embalaje", IsPercentage = false, Value = 1, IsActive = true },
                new ExtraTax { Name = "Especial", IsPercentage = true, Value = 5, IsActive = true },
                new ExtraTax { Name = "Apagado", IsPercentage = true, Value = 50, IsActive = false },
            };

            var cuentas = CalculadoraPedido.Calcular(new[] { (10m, 2), (20m, 1) }, Ajustes, extras);

            Assert.Equal(40m, cuentas.Subtotal);
            Assert.Equal(6m, cuentas.Iva);
            Assert.Equal(3m, cuentas.TotalImpuestosExtra); // 1 fijo + 5 % de 40
            Assert.Equal(52.50m, cuentas.Total);
        }

        [Fact]
        public void Calcular_cobra_el_iva_despues_del_cupon()
        {
            var cupon = new Coupon { Code = "MITAD", DiscountPercent = 50 };

            var cuentas = CalculadoraPedido.Calcular(new[] { (100m, 1) }, Ajustes, Array.Empty<ExtraTax>(), cupon);

            Assert.Equal(50m, cuentas.Descuento);
            Assert.Equal(7.50m, cuentas.Iva);
            Assert.Equal(61m, cuentas.Total);
        }

        [Fact]
        public void MotivoCuponInvalido_explica_cada_caso()
        {
            var ahora = new DateTime(2026, 12, 28, 0, 0, 0, DateTimeKind.Utc);

            Assert.Null(CalculadoraPedido.MotivoCuponInvalido(new Coupon { IsActive = true }, 10, ahora));
            Assert.Contains("no existe", CalculadoraPedido.MotivoCuponInvalido(null, 10, ahora));
            Assert.Contains("venció", CalculadoraPedido.MotivoCuponInvalido(new Coupon { ExpiresAt = ahora }, 10, ahora));
            Assert.Contains("máximo", CalculadoraPedido.MotivoCuponInvalido(new Coupon { MaxUses = 1, UsedCount = 1 }, 10, ahora));
            Assert.Contains("desde", CalculadoraPedido.MotivoCuponInvalido(new Coupon { MinSubtotal = 50 }, 10, ahora));
        }

        [Fact]
        public void ExtensionReal_no_se_deja_enganar_por_el_nombre()
        {
            Assert.Equal(".png", AlmacenDeImagenes.ExtensionReal(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0, 0, 0, 0, 0, 0, 0, 0 }));
            Assert.Null(AlmacenDeImagenes.ExtensionReal("<html><script>"u8));
        }
    }
}
