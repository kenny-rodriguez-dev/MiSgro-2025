namespace Proyecto_ecommerce.Services
{
    // Reúne en un solo lugar lo que se sabe de las cuentas de prueba
    public static class CuentasDePrueba
    {
        // Final del correo de todas las cuentas de prueba. ".test" es una terminación reservada: nunca será un correo real
        public const string Dominio = "@misgro.test";

        // Texto que se muestra cuando alguien intenta cambiar la contraseña de una cuenta de prueba
        public const string MensajeNoCambiar = "Esta es una cuenta de prueba compartida: su contraseña no se puede cambiar.";

        // Devuelve true si el correo pertenece a una cuenta de prueba
        public static bool EsDePrueba(string? correo) =>
            correo != null && correo.Trim().EndsWith(Dominio, StringComparison.OrdinalIgnoreCase);
    }
}
