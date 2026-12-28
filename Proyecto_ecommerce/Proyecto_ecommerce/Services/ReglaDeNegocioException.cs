namespace Proyecto_ecommerce.Services
{
    // Se lanza cuando algo no se puede hacer por una regla de la tienda (por ejemplo, no hay stock).
    // Su mensaje está escrito para que lo lea el cliente
    public class ReglaDeNegocioException : Exception
    {
        public ReglaDeNegocioException(string mensaje) : base(mensaje) { }
    }
}
