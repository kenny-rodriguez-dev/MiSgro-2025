using System.Text.RegularExpressions;

namespace Dominio.Reglas
{
    // Qué debe tener una contraseña y cada cuánto se puede cambiar
    public static class Contrasenas
    {
        private const double HorasEntreCambios = 24;

        private static readonly Regex Segura = new(@"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^A-Za-z0-9]).{8,}$");

        // Revisa que la contraseña sea segura
        public static void Revisar(string contrasena, string nombre = "La contraseña")
        {
            if (!Segura.IsMatch(contrasena))
                throw new ReglaDeNegocioException($"{nombre} debe tener al menos 8 caracteres, incluyendo mayúsculas, minúsculas, dígitos y símbolos.");
        }

        // Devuelve cuántas horas faltan para poder cambiarla otra vez, o 0 si ya se puede
        public static double HorasQueFaltan(DateTime? ultimoCambio, DateTime ahora) =>
            ultimoCambio == null ? 0 : Math.Max(0, HorasEntreCambios - (ahora - ultimoCambio.Value).TotalHours);
    }
}
