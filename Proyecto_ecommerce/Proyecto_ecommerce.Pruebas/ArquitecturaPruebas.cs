using Aplicacion.CasosDeUso;
using Dominio.Entidades;
using Dominio.Reglas;

namespace Proyecto_ecommerce.Pruebas
{
    // Estas pruebas no usan la base de datos
    public class ArquitecturaPruebas
    {
        // Si alguien usa SQL Server o ASP.NET dentro de las reglas, esta prueba falla
        [Theory]
        [InlineData(typeof(Pedidos))]
        [InlineData(typeof(Order))]
        public void El_centro_no_depende_de_la_base_de_datos_ni_de_la_web(Type tipo)
        {
            var referencias = tipo.Assembly.GetReferencedAssemblies().Select(r => r.Name!);

            Assert.DoesNotContain(referencias, r =>
                r is "Infraestructura" or "Proyecto_ecommerce" || r.StartsWith("Microsoft.EntityFrameworkCore") || r.StartsWith("Microsoft.AspNetCore"));
        }

        [Fact]
        public void Al_quinto_codigo_equivocado_se_bloquea_por_dos_minutos()
        {
            var ahora = new DateTime(2026, 12, 28, 10, 0, 0, DateTimeKind.Utc);
            var codigo = new PasswordResetCode { Email = "ana@ejemplo.com", Code = "123456", ExpiresAt = ahora.AddMinutes(2) };

            for (var i = 0; i < 4; i++) codigo.RegistrarFallo(ahora);
            Assert.False(codigo.EstaBloqueado(ahora));

            codigo.RegistrarFallo(ahora);
            Assert.True(codigo.EstaBloqueado(ahora));
            Assert.False(codigo.EstaBloqueado(ahora.AddMinutes(3)));
        }

        [Theory]
        [InlineData("corta1!")]
        [InlineData("sinmayuscula1!")]
        [InlineData("SinNumeros!")]
        [InlineData("SinSimbolos1")]
        public void Las_contrasenas_faciles_se_rechazan(string contrasena) =>
            Assert.Throws<ReglaDeNegocioException>(() => Contrasenas.Revisar(contrasena));
    }
}
