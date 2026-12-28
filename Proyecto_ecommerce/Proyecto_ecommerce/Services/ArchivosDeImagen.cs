namespace Proyecto_ecommerce.Services
{
    // Guarda y borra las imágenes que se suben a la tienda
    public static class ArchivosDeImagen
    {
        // Tamaño máximo de una foto de reseña: 2 MB
        public const int MaximoBytes = 2 * 1024 * 1024;

        // Guarda la foto con un nombre al azar y devuelve su dirección
        public static async Task<string> GuardarAsync(IWebHostEnvironment entorno, IFormFile archivo, string carpeta)
        {
            if (archivo.Length == 0 || archivo.Length > MaximoBytes) throw new ReglaDeNegocioException("La foto debe pesar menos de 2 MB.");

            var inicio = new byte[12];
            await using var entrada = archivo.OpenReadStream();
            await entrada.ReadExactlyAsync(inicio.AsMemory(0, (int)Math.Min(12, archivo.Length)));
            // Mira los primeros bytes: el nombre del archivo se puede cambiar, el contenido no engaña
            var extension = ExtensionReal(inicio) ?? throw new ReglaDeNegocioException("La foto debe ser JPG, PNG o WEBP.");

            var destino = Path.Combine(entorno.WebRootPath, "images", carpeta);
            Directory.CreateDirectory(destino);
            var nombre = $"{Guid.NewGuid():N}{extension}";
            entrada.Position = 0;
            await using var salida = File.Create(Path.Combine(destino, nombre));
            await entrada.CopyToAsync(salida);
            return $"/images/{carpeta}/{nombre}";
        }

        public static void Borrar(IWebHostEnvironment entorno, string direccion)
        {
            // Las imágenes de los datos de prueba y las que están en otra página no se tocan
            if (direccion.StartsWith("http") || ImagenesPermitidas.EsDePrueba(direccion)) return;
            var ruta = Path.Combine(entorno.WebRootPath, direccion.TrimStart('/'));
            if (File.Exists(ruta)) File.Delete(ruta);
        }

        // Cada formato de imagen empieza siempre con los mismos bytes
        public static string? ExtensionReal(ReadOnlySpan<byte> b)
        {
            if (b.Length >= 3 && b[0] == 0xFF && b[1] == 0xD8 && b[2] == 0xFF) return ".jpg";
            if (b.Length >= 4 && b[0] == 0x89 && b[1] == (byte)'P' && b[2] == (byte)'N' && b[3] == (byte)'G') return ".png";
            if (b.Length >= 12 && b[..4].SequenceEqual("RIFF"u8) && b.Slice(8, 4).SequenceEqual("WEBP"u8)) return ".webp";
            return null;
        }
    }
}
