using Dominio.Reglas;
using Microsoft.AspNetCore.Diagnostics;

namespace Proyecto_ecommerce.Errores
{
    // Convierte los errores en respuestas HTTP. Así los controladores no necesitan un try/catch cada uno
    public class ManejadorDeErrores : IExceptionHandler
    {
        private readonly ILogger<ManejadorDeErrores> _registro;

        public ManejadorDeErrores(ILogger<ManejadorDeErrores> registro) => _registro = registro;

        public async ValueTask<bool> TryHandleAsync(HttpContext contexto, Exception error, CancellationToken cancelar)
        {
            if (error is ReglaDeNegocioException regla)
            {
                // Una regla de la tienda no se cumplió: se le explica al cliente
                contexto.Response.StatusCode = regla.Tipo switch
                {
                    TipoDeError.NoEncontrado => StatusCodes.Status404NotFound,
                    TipoDeError.SinPermiso => StatusCodes.Status403Forbidden,
                    _ => StatusCodes.Status400BadRequest,
                };
                await contexto.Response.WriteAsJsonAsync(regla.Message, cancelar);
                return true;
            }

            // Error inesperado: el detalle se queda en el registro del servidor y no se muestra
            _registro.LogError(error, "Error inesperado en {Ruta}", contexto.Request.Path);
            contexto.Response.StatusCode = StatusCodes.Status500InternalServerError;
            await contexto.Response.WriteAsJsonAsync("Ocurrió un error. Intenta de nuevo en unos minutos.", cancelar);
            return true;
        }
    }
}
