using System.Security.Claims;
using Aplicacion.Dtos;
using Microsoft.AspNetCore.Mvc;

namespace Proyecto_ecommerce.Controllers
{
    // Lo que usan todos los controladores. Reciben la petición, llaman a un caso de uso y responden:
    // las reglas de la tienda están en el proyecto Aplicacion
    [ApiController]
    [Route("api/[controller]")]
    public abstract class ControladorBase : ControllerBase
    {
        // Quien inició sesión
        protected Persona Quien => User.APersona();
    }

    // Saca los datos que vienen en el token
    public static class DatosDelToken
    {
        // El número y el rol salen del token, no de lo que escriba el navegador
        public static Persona APersona(this ClaimsPrincipal usuario) =>
            new(int.TryParse(usuario.FindFirst("userId")?.Value, out var id) ? id : 0, usuario.FindFirst(ClaimTypes.Role)?.Value ?? "");

        public static ArchivoSubido AArchivo(this IFormFile archivo) => new(archivo.FileName, archivo.Length, archivo.OpenReadStream());
    }
}
