namespace Dominio.Reglas
{
    // Tipos de error
    public enum TipoDeError { Invalido, NoEncontrado, SinPermiso }

    // Se lanza cuando algo no se puede hacer por una regla de la tienda (por ejemplo, no hay stock).
    // Su mensaje está escrito para que lo lea el cliente. El código HTTP lo decide la API
    public class ReglaDeNegocioException : Exception
    {
        public TipoDeError Tipo { get; }

        public ReglaDeNegocioException(string mensaje, TipoDeError tipo = TipoDeError.Invalido) : base(mensaje) => Tipo = tipo;

        public static ReglaDeNegocioException NoEncontrado(string mensaje) => new(mensaje, TipoDeError.NoEncontrado);
        public static ReglaDeNegocioException SinPermiso() => new("No tienes permiso para hacer esto.", TipoDeError.SinPermiso);
    }
}
