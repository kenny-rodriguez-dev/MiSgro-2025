using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Aplicacion.Puertos.Salida;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using Dominio.Entidades;

namespace Infraestructura.Servicios
{
    // Crea el token JWT que identifica a la persona después de iniciar sesión
    public class TokenService : IGeneradorDeTokens
    {
        private readonly IConfiguration _configuracion;

        public TokenService(IConfiguration configuracion) => _configuracion = configuracion;

        public string Crear(User usuario)
        {
            // Program.cs ya comprobó al arrancar que la clave existe y es segura
            var clave = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_configuracion["Jwt:Key"]!));
            var datos = new[]
            {
                new Claim(JwtRegisteredClaimNames.Sub, usuario.Email),
                new Claim(JwtRegisteredClaimNames.Email, usuario.Email),
                new Claim("userId", usuario.Id.ToString()),
                new Claim(ClaimTypes.Role, usuario.Role), // Lo usan los [Authorize(Roles = "...")]
                new Claim("firstName", usuario.FirstName ?? ""),
                new Claim("lastName", usuario.LastName ?? ""),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            };
            var token = new JwtSecurityTokenHandler().CreateToken(new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(datos),
                Expires = DateTime.UtcNow.AddHours(_configuracion.GetValue("Jwt:HoursToExpire", 1.0)),
                Issuer = _configuracion["Jwt:Issuer"],
                Audience = _configuracion["Jwt:Audience"],
                SigningCredentials = new SigningCredentials(clave, SecurityAlgorithms.HmacSha256),
            });
            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}
