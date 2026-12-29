using Aplicacion.Dtos;
using Aplicacion.Puertos.Entrada;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Proyecto_ecommerce.Controllers
{
    // Usuarios registrados, para el personal
    [Authorize(Roles = "Admin,Supervisor")]
    public class UsersController : ControladorBase
    {
        private readonly IAdministracion _administracion;

        public UsersController(IAdministracion administracion) => _administracion = administracion;

        // GET: api/users
        [HttpGet]
        public async Task<IActionResult> GetAll() => Ok(await _administracion.UsuariosAsync(Quien));

        // PATCH: api/users/{id}/role
        // Solo el Admin cambia roles: un Supervisor no puede darse más permisos
        [HttpPatch("{id}/role")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> UpdateRole(int id, [FromBody] RoleUpdateRequest datos)
        {
            var usuario = await _administracion.CambiarRolAsync(Quien, id, datos.NewRole);
            return Ok(new { Message = "Rol actualizado con éxito.", User = new { usuario.Id, usuario.Role } });
        }
    }
}
