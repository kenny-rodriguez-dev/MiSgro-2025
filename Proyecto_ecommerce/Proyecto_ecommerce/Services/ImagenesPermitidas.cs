namespace Proyecto_ecommerce.Services
{
    // Comprueba que los archivos que se suben a la tienda sean imágenes
    public static class ImagenesPermitidas
    {
        // Únicos tipos de archivo que se aceptan
        private static readonly string[] Extensiones = { ".jpg", ".jpeg", ".png", ".webp", ".gif" };

        // Texto que se muestra cuando el archivo no es una imagen permitida
        public const string Mensaje = "Solo se permiten imágenes JPG, PNG, WEBP o GIF.";

        // Devuelve true si el nombre del archivo termina en una extensión permitida
        public static bool EsImagen(string nombreArchivo) =>
            Extensiones.Contains(Path.GetExtension(nombreArchivo).ToLowerInvariant());

        // Devuelve true si la imagen viene con los datos de prueba; esas no se borran del servidor
        public static bool EsDePrueba(string ruta) =>
            ruta.StartsWith("/images/demo/", StringComparison.OrdinalIgnoreCase);
    }
}
