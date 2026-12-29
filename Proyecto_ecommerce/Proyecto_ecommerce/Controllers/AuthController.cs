using Aplicacion.Dtos;
using Aplicacion.Puertos.Entrada;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Proyecto_ecommerce.Controllers
{
    // Registro, inicio de sesión y contraseñas
    public class AuthController : ControladorBase
    {
        private readonly IAutenticacion _autenticacion;

        public AuthController(IAutenticacion autenticacion) => _autenticacion = autenticacion;

        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterRequest datos)
        {
            var faltaConfirmar = await _autenticacion.RegistrarAsync(datos);
            return Ok(new { message = faltaConfirmar ? "Te enviamos un código a tu correo." : "Usuario registrado con éxito.", needsConfirmation = faltaConfirmar });
        }

        [HttpPost("confirmemail")]
        public async Task<IActionResult> ConfirmEmail([FromBody] ConfirmEmailRequest datos)
        {
            await _autenticacion.ConfirmarCorreoAsync(datos);
            return Ok("Correo confirmado. Ya puedes iniciar sesión.");
        }

        [HttpPost("resendconfirmation")]
        public async Task<IActionResult> ResendConfirmation([FromBody] EmailRequest datos)
        {
            await _autenticacion.ReenviarCodigoAsync(datos.Email);
            // La respuesta es siempre la misma: no revela si ese correo tiene una cuenta
            return Ok("Si tu cuenta está pendiente, te enviamos un código. Espera un minuto antes de pedir otro.");
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginRequest datos)
        {
            var entrada = await _autenticacion.EntrarAsync(datos);
            if (entrada.Success) return Ok(Sesion(entrada));
            return entrada.NeedsConfirmation
                ? StatusCode(403, new { success = false, needsConfirmation = true, message = entrada.Message })
                : Unauthorized(new { success = false, message = entrada.Message });
        }

        // GET: api/auth/google/callback?code=...
        [HttpGet("google/callback")]
        public Task<IActionResult> GoogleCallback([FromQuery] string? code) => EntrarCon("Google", code);

        // GET: api/auth/facebook/callback?code=...
        [HttpGet("facebook/callback")]
        public Task<IActionResult> FacebookCallback([FromQuery] string? code) => EntrarCon("Facebook", code);

        private async Task<IActionResult> EntrarCon(string proveedor, string? codigo)
        {
            var entrada = await _autenticacion.EntrarConProveedorAsync(proveedor, codigo);
            return Ok(entrada.Success ? Sesion(entrada) : new { success = false, message = entrada.Message });
        }

        private static object Sesion(ResultadoDeEntrada entrada) => new { success = true, token = entrada.Token, userData = entrada.UserData };

        [HttpPost("sendresetcode")]
        public async Task<IActionResult> SendResetCode([FromBody] EmailRequest datos)
        {
            await _autenticacion.PedirCodigoDeContrasenaAsync(datos.Email);
            return Ok("Código enviado al correo.");
        }

        [HttpPost("verifyresetcode")]
        public async Task<IActionResult> VerifyResetCode([FromBody] VerifyCodeRequest datos)
        {
            await _autenticacion.VerificarCodigoDeContrasenaAsync(datos);
            return Ok("Código válido. Puedes proceder a cambiar la contraseña.");
        }

        [HttpPost("setlocalpassword")]
        public async Task<IActionResult> SetLocalPassword([FromBody] SetPasswordRequest datos)
        {
            await _autenticacion.CambiarContrasenaConCodigoAsync(datos);
            return Ok("Contraseña local modificada con éxito.");
        }

        [HttpPut("changepassword")]
        [Authorize]
        public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest datos)
        {
            // Cada persona solo cambia su propia contraseña
            if (datos.UserId != Quien.Id) return Forbid();
            await _autenticacion.CambiarContrasenaAsync(datos);
            return Ok("Contraseña actualizada correctamente.");
        }
    }
}
