namespace Dominio.Reglas
{
    // Comprueba que los archivos que se suben a la tienda sean imágenes
    public static class ImagenesPermitidas
    {
        // Únicos tipos de archivo que se aceptan
        private static readonly string[] Extensiones = { ".jpg", ".jpeg", ".png", ".webp", ".gif" };

        public static void Revisar(string nombreArchivo)
        {
            if (!Extensiones.Contains(Path.GetExtension(nombreArchivo).ToLowerInvariant()))
                throw new ReglaDeNegocioException("Solo se permiten imágenes JPG, PNG, WEBP o GIF.");
        }

        // Devuelve true si la imagen viene con los datos de prueba; esas no se borran del servidor
        public static bool EsDePrueba(string ruta) =>
            ruta.StartsWith("/images/demo/", StringComparison.OrdinalIgnoreCase);
    }
}
