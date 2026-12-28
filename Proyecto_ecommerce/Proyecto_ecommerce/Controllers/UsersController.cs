using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Proyecto_ecommerce.Data;
using Proyecto_ecommerce.Models;
using Proyecto_ecommerce.Services;

namespace Proyecto_ecommerce.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Admin,Supervisor")]
    public class UsersController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly PrivacidadDemo _privacidad;

        public UsersController(AppDbContext context, PrivacidadDemo privacidad)
        {
            _context = context;
            _privacidad = privacidad;
        }

        // GET: api/users
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            // Devuelve solo lo que la pantalla necesita: la contraseña cifrada nunca sale de la API
            var users = await _context.Users
                .Where(u => u.DeletedAt == null)
                .Select(u => new { u.Id, u.FirstName, u.LastName, u.Email, u.Role, u.CreatedAt })
                .ToListAsync();
            // En la demo, las personas reales aparecen solo con su número
            var ocultos = await _privacidad.UsuariosOcultos(User);
            return Ok(users.Select(u => ocultos.Contains(u.Id)
                ? new { u.Id, FirstName = "Usuario", LastName = $"#{u.Id}", Email = PrivacidadDemo.Oculto, u.Role, u.CreatedAt }
                : u));
        }

        // PATCH: api/users/{id}/role
        // Solo el Admin cambia roles: un Supervisor no puede darse más permisos
        [HttpPatch("{id}/role")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> UpdateRole(int id, [FromBody] RoleUpdateRequest request)
        {
            if (request.NewRole is not ("User" or "Supervisor" or "Admin"))
                return BadRequest("Ese rol no existe.");

            var user = await _context.Users.FindAsync(id);

            if (user == null)
                return NotFound("Usuario no encontrado.");

            // Las cuentas de prueba conservan su rol para que el siguiente visitante pueda usarlas
            if (CuentasDePrueba.EsDePrueba(user.Email))
                return BadRequest("Esta es una cuenta de prueba compartida: su rol no se puede cambiar.");

            // En la demo la cuenta Admin es pública: desde ahí no se cambia el rol de una persona real
            if (!await _privacidad.PuedeVer(User, id))
                return BadRequest("En la demo no se puede cambiar el rol de una persona real.");

            user.Role = request.NewRole;
            await _context.SaveChangesAsync();
            return Ok(new { Message = "Rol actualizado con éxito.", User = new { user.Id, user.Role } });
        }
    }

    public class RoleUpdateRequest
    {
        public string NewRole { get; set; } = null!;
    }
}
