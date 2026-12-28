using Aplicacion.Dtos;
using Aplicacion.Puertos.Salida;
using Dominio.Reglas;
using Microsoft.AspNetCore.Hosting;

namespace Infraestructura.Servicios
{
    // Guarda y borra las imágenes en la carpeta wwwroot/images del servidor
    public class AlmacenDeImagenes : IAlmacenDeImagenes
    {
        // Tamaño máximo de una foto de reseña: 2 MB
        private const int MaximoBytes = 2 * 1024 * 1024;

        private readonly IWebHostEnvironment _entorno;

        public AlmacenDeImagenes(IWebHostEnvironment entorno) => _entorno = entorno;

        public Task<string> GuardarAsync(ArchivoSubido archivo) =>
            EscribirAsync(archivo.Contenido, "", Path.GetRandomFileName() + Path.GetExtension(archivo.Nombre).ToLowerInvariant());

        public async Task<string> GuardarFotoAsync(ArchivoSubido archivo)
        {
            if (archivo.Tamano == 0 || archivo.Tamano > MaximoBytes) throw new ReglaDeNegocioException("La foto debe pesar menos de 2 MB.");

            var inicio = new byte[12];
            await archivo.Contenido.ReadExactlyAsync(inicio.AsMemory(0, (int)Math.Min(12, archivo.Tamano)));
            // Mira los primeros bytes: el nombre del archivo se puede cambiar, el contenido no engaña
            var extension = ExtensionReal(inicio) ?? throw new ReglaDeNegocioException("La foto debe ser JPG, PNG o WEBP.");
            archivo.Contenido.Position = 0;
            return await EscribirAsync(archivo.Contenido, "reviews", $"{Guid.NewGuid():N}{extension}");
        }

        // Guarda el archivo con un nombre al azar y devuelve su dirección
        private async Task<string> EscribirAsync(Stream contenido, string carpeta, string nombre)
        {
            var destino = Path.Combine(_entorno.WebRootPath, "images", carpeta);
            Directory.CreateDirectory(destino);
            await using var salida = File.Create(Path.Combine(destino, nombre));
            await contenido.CopyToAsync(salida);
            return carpeta == "" ? $"/images/{nombre}" : $"/images/{carpeta}/{nombre}";
        }

        public void Borrar(string direccion)
        {
            // Las imágenes de los datos de prueba y las que están en otra página no se tocan
            if (direccion.StartsWith("http") || ImagenesPermitidas.EsDePrueba(direccion)) return;
            var ruta = Path.Combine(_entorno.WebRootPath, direccion.TrimStart('/'));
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
