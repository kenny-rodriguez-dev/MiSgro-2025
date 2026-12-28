using Aplicacion.Puertos.Entrada;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Proyecto_ecommerce.Controllers;

namespace Proyecto_ecommerce.Filtros
{
    // Se ejecuta antes de cada acción de la API que recibe un "userId".
    // Evita que una persona vea o cambie los datos de otra escribiendo un número distinto en la dirección.
    public class SoloDatosPropiosFilter : IAsyncActionFilter
    {
        private readonly IPrivacidadDemo _privacidad;

        public SoloDatosPropiosFilter(IPrivacidadDemo privacidad) => _privacidad = privacidad;

        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            // Si la acción no recibe un userId, no hay nada que revisar y continúa
            if (context.ActionArguments.TryGetValue("userId", out var valor) && valor is int userId)
            {
                // Sin sesión iniciada no se entregan datos de nadie
                if (context.HttpContext.User.Identity?.IsAuthenticated != true)
                {
                    context.Result = new UnauthorizedResult();
                    return;
                }

                // Cada persona ve lo suyo. El personal puede consultar a otros usuarios,
                // pero en la demo ni siquiera el personal puede abrir los datos de una persona real
                var quien = context.HttpContext.User.APersona();
                if (quien.Id != userId && (!quien.EsPersonal || !await _privacidad.PuedeVerAsync(quien, userId)))
                {
                    context.Result = new ForbidResult();
                    return;
                }
            }

            // Todo en orden: la acción se ejecuta normalmente
            await next();
        }
    }
}
