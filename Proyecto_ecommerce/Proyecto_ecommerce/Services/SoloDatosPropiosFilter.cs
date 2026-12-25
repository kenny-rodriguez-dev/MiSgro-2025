using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Proyecto_ecommerce.Services
{
    // Se ejecuta antes de cada acción de la API que recibe un "userId".
    // Evita que una persona vea o cambie los datos de otra escribiendo un número distinto en la dirección.
    public class SoloDatosPropiosFilter : IAsyncActionFilter
    {
        private readonly PrivacidadDemo _privacidad;

        public SoloDatosPropiosFilter(PrivacidadDemo privacidad)
        {
            _privacidad = privacidad;
        }

        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            // Si la acción no recibe un userId, no hay nada que revisar y continúa
            if (!context.ActionArguments.TryGetValue("userId", out var valor) || valor is not int userId)
            {
                await next();
                return;
            }

            var persona = context.HttpContext.User;

            // Sin sesión iniciada no se entregan datos de nadie
            if (persona.Identity?.IsAuthenticated != true)
            {
                context.Result = new UnauthorizedResult();
                return;
            }

            // Los administradores y supervisores sí pueden consultar a otros usuarios
            var esPersonal = persona.IsInRole("Admin") || persona.IsInRole("Supervisor");
            // Número del usuario que inició sesión, guardado dentro de su token
            var propioId = persona.FindFirst("userId")?.Value;

            // Si pide los datos de otra persona y no es parte del personal, se rechaza
            if (!esPersonal && propioId != userId.ToString())
            {
                context.Result = new ForbidResult();
                return;
            }

            // En la demo, ni siquiera el personal puede abrir los datos de una persona real
            if (esPersonal && !await _privacidad.PuedeVer(persona, userId))
            {
                context.Result = new ForbidResult();
                return;
            }

            // Todo en orden: la acción se ejecuta normalmente
            await next();
        }
    }
}
