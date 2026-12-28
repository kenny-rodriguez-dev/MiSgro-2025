using System.Security.Claims;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Proyecto_ecommerce.Data;
using Proyecto_ecommerce.Dtos;
using Proyecto_ecommerce.Models;
using Proyecto_ecommerce.Services;

namespace Proyecto_ecommerce.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly AppDbContext _db;
        private readonly TokenService _tokens;
        private readonly ProveedoresExternos _externos;
        private readonly IEmailService _correo;

        // Minutos que dura el código para confirmar el correo, y cuántas veces se puede fallar
        private const int MinutosConfirmacion = 15;
        private const int IntentosConfirmacion = 5;

        public AuthController(AppDbContext db, TokenService tokens, ProveedoresExternos externos, IEmailService correo)
        {
            _db = db;
            _tokens = tokens;
            _externos = externos;
            _correo = correo;
        }

        // Lo que recibe la página al iniciar sesión: el token y los datos básicos de la persona
        private object Sesion(User user) => new
        {
            success = true,
            token = _tokens.Crear(user),
            userData = new { user.Id, user.FirstName, user.LastName, user.Email, user.Role },
        };

        private bool IsPasswordComplex(string password)
        {
            var pattern = @"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^A-Za-z0-9]).{8,}$";
            return Regex.IsMatch(password, pattern);
        }

        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterRequest datos)
        {
            var correo = datos.Email.Trim();
            // Ese final de correo es solo para las cuentas de prueba
            if (CuentasDePrueba.EsDePrueba(correo))
                return BadRequest("Ese correo está reservado para las cuentas de prueba.");
            if (!IsPasswordComplex(datos.Password))
                return BadRequest("La contraseña debe tener al menos 8 caracteres, " +
                                  "incluyendo mayúsculas, minúsculas, dígitos y símbolos.");

            var usuario = await _db.Users.FirstOrDefaultAsync(u => u.Email == correo);
            // Si alguien se registró con ese correo pero nunca lo confirmó, se puede volver a intentar
            if (usuario != null && usuario.EmailConfirmed)
                return BadRequest("Ese email ya está registrado.");
            if (usuario == null)
            {
                usuario = new User { Email = correo };
                _db.Users.Add(usuario);
            }

            usuario.FirstName = datos.FirstName.Trim();
            usuario.LastName = datos.LastName.Trim();
            usuario.PasswordHash = BCrypt.Net.BCrypt.HashPassword(datos.Password);
            // Quien se registra siempre es cliente
            usuario.Role = "User";

            // Sin una cuenta de correo configurada no hay forma de enviar el código, así que se activa directamente
            if (!_correo.Configurado)
            {
                usuario.EmailConfirmed = true;
                await _db.SaveChangesAsync();
                return Ok(new { message = "Usuario registrado con éxito.", needsConfirmation = false });
            }

            await EnviarCodigoDeConfirmacion(usuario);
            return Ok(new { message = "Te enviamos un código a tu correo.", needsConfirmation = true });
        }

        // Crea un código nuevo, guarda su versión cifrada y lo envía
        private async Task EnviarCodigoDeConfirmacion(User usuario)
        {
            var codigo = System.Security.Cryptography.RandomNumberGenerator.GetInt32(100000, 1000000).ToString();
            usuario.ConfirmationCodeHash = BCrypt.Net.BCrypt.HashPassword(codigo);
            usuario.ConfirmationExpiresAt = DateTime.UtcNow.AddMinutes(MinutosConfirmacion);
            usuario.ConfirmationAttempts = 0;
            await _db.SaveChangesAsync();
            await _correo.SendEmailAsync(usuario.Email, "Confirma tu correo en MiSgro",
                PlantillasCorreo.Confirmacion(usuario.FirstName, codigo, MinutosConfirmacion));
        }

        [HttpPost("confirmemail")]
        public async Task<IActionResult> ConfirmEmail([FromBody] ConfirmEmailRequest datos)
        {
            var correo = datos.Email.Trim();
            var usuario = await _db.Users.FirstOrDefaultAsync(u => u.Email == correo && !u.EmailConfirmed);
            if (usuario?.ConfirmationCodeHash == null)
                return BadRequest("No hay una cuenta pendiente de confirmar con ese correo.");
            if (usuario.ConfirmationExpiresAt < DateTime.UtcNow || usuario.ConfirmationAttempts >= IntentosConfirmacion)
                return BadRequest("El código ya no sirve. Pide uno nuevo.");

            if (!BCrypt.Net.BCrypt.Verify(datos.Code, usuario.ConfirmationCodeHash))
            {
                usuario.ConfirmationAttempts++;
                await _db.SaveChangesAsync();
                return BadRequest($"Código incorrecto. Te quedan {IntentosConfirmacion - usuario.ConfirmationAttempts} intentos.");
            }

            usuario.EmailConfirmed = true;
            usuario.ConfirmationCodeHash = null;
            usuario.ConfirmationExpiresAt = null;
            await _db.SaveChangesAsync();
            await _correo.SendEmailAsync(usuario.Email, "Bienvenido a MiSgro", PlantillasCorreo.Bienvenida(usuario.FirstName));
            return Ok("Correo confirmado. Ya puedes iniciar sesión.");
        }

        [HttpPost("resendconfirmation")]
        public async Task<IActionResult> ResendConfirmation([FromBody] EmailRequest datos)
        {
            var correo = (datos.Email ?? "").Trim();
            var usuario = await _db.Users.FirstOrDefaultAsync(u => u.Email == correo && !u.EmailConfirmed);
            // Se espera un minuto entre códigos, para que nadie llene de mensajes un correo ajeno
            var ultimoEnvio = usuario?.ConfirmationExpiresAt?.AddMinutes(-MinutosConfirmacion);
            if (usuario != null && (ultimoEnvio == null || ultimoEnvio < DateTime.UtcNow.AddMinutes(-1)))
                await EnviarCodigoDeConfirmacion(usuario);
            // La respuesta es siempre la misma: no revela si ese correo tiene una cuenta
            return Ok("Si tu cuenta está pendiente, te enviamos un código. Espera un minuto antes de pedir otro.");
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginRequest model)
        {
            if (model == null) return BadRequest(new { success = false, message = "Solicitud inválida." });
            var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == model.Email);
            if (user == null)
                return Unauthorized(new { success = false, message = "Correo no registrado." });

            if (string.IsNullOrEmpty(user.PasswordHash)) // Caso para usuarios de social login sin contraseña local
                return Unauthorized(new { success = false, message = "Este correo fue registrado mediante un proveedor social. Por favor, inicia sesión con ese proveedor o define una contraseña local." });

            bool verified = BCrypt.Net.BCrypt.Verify(model.Password, user.PasswordHash);
            if (!verified)
                return Unauthorized(new { success = false, message = "Credenciales inválidas." });

            // La contraseña es correcta, pero falta confirmar el correo
            if (!user.EmailConfirmed)
                return StatusCode(403, new { success = false, needsConfirmation = true, message = "Confirma tu correo antes de iniciar sesión." });

            return Ok(Sesion(user));
        }

        [HttpPost("sendresetcode")]
        public async Task<IActionResult> SendResetCode([FromBody] EmailRequest req)
        {
            if (req == null || string.IsNullOrEmpty(req.Email))
                return BadRequest("Email requerido.");

            // Las cuentas de prueba son compartidas: su contraseña no se cambia
            if (CuentasDePrueba.EsDePrueba(req.Email))
                return BadRequest(CuentasDePrueba.MensajeNoCambiar);

            var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == req.Email);
            if (user == null)
            {
                return NotFound("No existe usuario con ese correo.");
            }

            var existingCodeInfo = await _db.PasswordResetCodes.FirstOrDefaultAsync(prc => prc.Email == req.Email);

            if (existingCodeInfo != null)
            {
                if (existingCodeInfo.BlockedUntil.HasValue && existingCodeInfo.BlockedUntil.Value > DateTime.UtcNow)
                {
                    var bloqueadoPor = (existingCodeInfo.BlockedUntil.Value - DateTime.UtcNow).TotalSeconds;
                    return BadRequest($"Demasiados intentos. Intenta de nuevo en {Math.Ceiling(bloqueadoPor)} segundos.");
                }
                // Si no está bloqueado, lo eliminamos para generar uno nuevo o si ya expiró
                _db.PasswordResetCodes.Remove(existingCodeInfo);
            }

            // Código de 6 dígitos creado con un generador seguro, para que no se pueda adivinar
            var code = System.Security.Cryptography.RandomNumberGenerator.GetInt32(100000, 1000000).ToString();
            var expires = DateTime.UtcNow.AddMinutes(2);

            var newCodeInfo = new PasswordResetCode
            {
                Email = req.Email,
                Code = code,
                ExpiresAt = expires,
                AttemptCount = 0,
                BlockedUntil = null // No bloqueado inicialmente
            };

            _db.PasswordResetCodes.Add(newCodeInfo);
            await _db.SaveChangesAsync();

            await _correo.SendEmailAsync(req.Email, "Código para cambiar contraseña", PlantillasCorreo.CodigoContrasena(code));

            return Ok("Código enviado al correo.");
        }

        [HttpPost("verifyresetcode")]
        public async Task<IActionResult> VerifyResetCode([FromBody] VerifyCodeRequest req)
        {
            if (req == null || string.IsNullOrEmpty(req.Email) || string.IsNullOrEmpty(req.Code))
                return BadRequest("Datos inválidos.");

            var stored = await _db.PasswordResetCodes.FirstOrDefaultAsync(prc => prc.Email == req.Email);
            if (stored == null)
                return NotFound("No se ha enviado código a ese correo o ya fue usado/expirado.");

            if (stored.BlockedUntil.HasValue && stored.BlockedUntil.Value > DateTime.UtcNow)
            {
                var bloqueadoPor = (stored.BlockedUntil.Value - DateTime.UtcNow).TotalSeconds;
                return BadRequest($"Demasiados intentos. Intenta de nuevo en {Math.Ceiling(bloqueadoPor)} segundos.");
            }

            if (DateTime.UtcNow > stored.ExpiresAt)
            {
                _db.PasswordResetCodes.Remove(stored);
                await _db.SaveChangesAsync();
                return BadRequest("El código ha expirado. Por favor, solicita uno nuevo.");
            }

            if (stored.Code != req.Code)
            {
                stored.AttemptCount++;
                if (stored.AttemptCount >= 5)
                {
                    stored.BlockedUntil = DateTime.UtcNow.AddMinutes(2);
                }
                await _db.SaveChangesAsync(); // Guardar el incremento de intentos y posible bloqueo

                if (stored.BlockedUntil.HasValue && stored.BlockedUntil.Value > DateTime.UtcNow)
                    return BadRequest("Código incorrecto. Demasiados intentos fallidos. Intenta de nuevo en 2 minutos.");
                else
                    return BadRequest($"Código incorrecto. Intentos restantes: {5 - stored.AttemptCount}");
            }
            // Código correcto, pero no lo eliminamos aún. Se eliminará al cambiar la contraseña.
            return Ok("Código válido. Puedes proceder a cambiar la contraseña.");
        }

        [HttpPost("setlocalpassword")]
        public async Task<IActionResult> SetLocalPassword([FromBody] SetPasswordRequest req)
        {
            if (req == null || string.IsNullOrEmpty(req.Email) || string.IsNullOrEmpty(req.NewPassword))
                return BadRequest("Datos inválidos para definir/cambiar contraseña.");

            var codeInfo = await _db.PasswordResetCodes.FirstOrDefaultAsync(prc => prc.Email == req.Email);
            if (codeInfo == null)
            {
                return BadRequest("No se encontró una solicitud de restablecimiento de contraseña válida o el código ya fue usado/expiró. Solicita uno nuevo.");
            }
            if (DateTime.UtcNow > codeInfo.ExpiresAt)
            {
                _db.PasswordResetCodes.Remove(codeInfo);
                await _db.SaveChangesAsync();
                return BadRequest("El código ha expirado. Por favor, solicita uno nuevo.");
            }
            if (codeInfo.BlockedUntil.HasValue && codeInfo.BlockedUntil.Value > DateTime.UtcNow)
            {
                return BadRequest("La verificación de código está bloqueada debido a demasiados intentos. Solicita uno nuevo después del período de bloqueo.");
            }
            // Vuelve a comprobar el código: sin esto, cualquiera podría cambiar la contraseña de otra persona solo con su correo
            if (codeInfo.Code != req.Code)
            {
                codeInfo.AttemptCount++;
                if (codeInfo.AttemptCount >= 5)
                {
                    codeInfo.BlockedUntil = DateTime.UtcNow.AddMinutes(2);
                }
                await _db.SaveChangesAsync();
                return BadRequest("El código no es correcto. Vuelve a verificarlo.");
            }

            var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == req.Email);
            if (user == null)
                return NotFound("Usuario no encontrado.");

            if (!IsPasswordComplex(req.NewPassword))
            {
                return BadRequest("La contraseña debe tener al menos 8 caracteres, " +
                                  "incluyendo mayúsculas, minúsculas, dígitos y símbolos.");
            }

            const double HOURS_BETWEEN_CHANGES = 24; // O el valor que consideres apropiado
            if (user.LastPasswordChange.HasValue && user.LastPasswordChangeMethod == "LocalReset") // Chequea solo si el último fue LocalReset
            {
                var timeSinceLast = DateTime.UtcNow - user.LastPasswordChange.Value;
                if (timeSinceLast.TotalHours < HOURS_BETWEEN_CHANGES)
                {
                    var falta = HOURS_BETWEEN_CHANGES - timeSinceLast.TotalHours;
                    return BadRequest($"No puedes cambiar tu contraseña tan seguido usando este método. Espera {falta:F1} horas más.");
                }
            }

            user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(req.NewPassword);
            user.LastPasswordChange = DateTime.UtcNow;
            user.LastPasswordChangeMethod = "LocalReset";
            // Recibió el código en su correo, así que queda demostrado que es suyo
            user.EmailConfirmed = true;

            _db.PasswordResetCodes.Remove(codeInfo); // Eliminar el código después de un uso exitoso
            await _db.SaveChangesAsync();

            await _correo.SendEmailAsync(req.Email, "Contraseña actualizada", PlantillasCorreo.Aviso("Contraseña actualizada",
                "Tu contraseña ha sido cambiada con éxito usando el código de verificación. Si no fuiste tú, ponte en contacto con soporte."));
            return Ok("Contraseña local modificada con éxito.");
        }

        [HttpPut("changepassword")]
        [Authorize] // Solo usuarios autenticados pueden acceder
        public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest req)
        {
            // Obtener el userId del token JWT para mayor seguridad
            var userIdFromToken = User.FindFirstValue("userId");
            if (string.IsNullOrEmpty(userIdFromToken) || !int.TryParse(userIdFromToken, out int tokenUserId))
            {
                return Unauthorized("Token inválido o userId no encontrado en el token.");
            }

            if (req == null ||
                string.IsNullOrEmpty(req.OldPassword) ||
                string.IsNullOrEmpty(req.NewPassword) ||
                string.IsNullOrEmpty(req.ConfirmPassword))
            {
                return BadRequest("Datos incompletos para cambiar contraseña.");
            }
            // req.UserId ahora es solo para verificación, la autoridad es el tokenUserId
            if (req.UserId != tokenUserId)
            {
                return Forbid();
            }

            if (req.NewPassword != req.ConfirmPassword)
            {
                return BadRequest("Las contraseñas nuevas no coinciden.");
            }

            var user = await _db.Users.FindAsync(tokenUserId); // Usar userId del token
            if (user == null)
                return NotFound("Usuario no encontrado."); // Esto no debería pasar si el token es válido

            // Las cuentas de prueba son compartidas: su contraseña no se cambia
            if (CuentasDePrueba.EsDePrueba(user.Email))
                return BadRequest(CuentasDePrueba.MensajeNoCambiar);

            if (string.IsNullOrEmpty(user.PasswordHash)) // Usuario de social login sin contraseña local definida
            {
                return BadRequest("Este usuario no tiene una contraseña local definida. Use la opción 'Definir Contraseña Local'.");
            }

            bool verified = BCrypt.Net.BCrypt.Verify(req.OldPassword, user.PasswordHash);
            if (!verified)
                return BadRequest("La contraseña actual no coincide.");

            const double HOURS_BETWEEN_CHANGES = 24;
            if (user.LastPasswordChange.HasValue && user.LastPasswordChangeMethod == "AccountChange") // Chequea solo si el último fue AccountChange
            {
                var timeSinceLast = DateTime.UtcNow - user.LastPasswordChange.Value;
                if (timeSinceLast.TotalHours < HOURS_BETWEEN_CHANGES)
                {
                    var falta = HOURS_BETWEEN_CHANGES - timeSinceLast.TotalHours;
                    return BadRequest($"No puedes cambiar tu contraseña tan seguido desde tu cuenta. Espera {falta:F1} horas más.");
                }
            }

            if (!IsPasswordComplex(req.NewPassword))
            {
                return BadRequest("La contraseña nueva debe tener al menos 8 caracteres, " +
                                  "incluyendo mayúsculas, minúsculas, dígitos y símbolos.");
            }

            user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(req.NewPassword);
            user.LastPasswordChange = DateTime.UtcNow;
            user.LastPasswordChangeMethod = "AccountChange";
            await _db.SaveChangesAsync();

            await _correo.SendEmailAsync(user.Email, "Contraseña actualizada", PlantillasCorreo.Aviso("Contraseña actualizada",
                "Has cambiado tu contraseña exitosamente desde la configuración de tu cuenta. Si no fuiste tú, contáctanos de inmediato."));
            return Ok("Contraseña actualizada correctamente.");
        }


        // GET: api/auth/google/callback?code=...
        [HttpGet("google/callback")]
        public async Task<IActionResult> GoogleCallback([FromQuery] string? code) =>
            await EntrarConProveedor("Google", string.IsNullOrEmpty(code) ? null : await _externos.DesdeGoogleAsync(code));

        // GET: api/auth/facebook/callback?code=...
        [HttpGet("facebook/callback")]
        public async Task<IActionResult> FacebookCallback([FromQuery] string? code) =>
            await EntrarConProveedor("Facebook", string.IsNullOrEmpty(code) ? null : await _externos.DesdeFacebookAsync(code));

        // Inicia sesión con los datos de Google o Facebook. Si la persona no tiene cuenta, se la crea
        private async Task<IActionResult> EntrarConProveedor(string proveedor, PerfilExterno? perfil)
        {
            if (perfil == null || CuentasDePrueba.EsDePrueba(perfil.Correo))
                return Ok(new { success = false, message = $"No se pudo iniciar sesión con {proveedor}." });

            var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == perfil.Correo);
            if (user == null)
            {
                user = new User { FirstName = perfil.Nombre, LastName = perfil.Apellido, Email = perfil.Correo, PasswordHash = "", Role = "User", EmailConfirmed = true };
                _db.Users.Add(user);
                await _db.SaveChangesAsync();
                // Si Facebook no compartió el correo, no hay a dónde enviar la bienvenida
                if (!user.Email.EndsWith(ProveedoresExternos.DominioSinCorreo))
                    await _correo.SendEmailAsync(user.Email, "Bienvenido a MiSgro", PlantillasCorreo.Bienvenida(user.FirstName));
            }
            else if (!user.EmailConfirmed)
            {
                // Alguien se registró con este correo sin confirmarlo. El dueño real acaba de demostrar que es suyo:
                // se confirma la cuenta y se borra esa contraseña, porque pudo ponerla otra persona
                user.EmailConfirmed = true;
                user.PasswordHash = "";
                user.ConfirmationCodeHash = null;
                await _db.SaveChangesAsync();
            }
            return Ok(Sesion(user));
        }

        // Clases internas para solicitudes y perfiles
        public class LoginRequest
        {
            public string Email { get; set; } = "";
            public string Password { get; set; } = "";
        }
        public class EmailRequest
        {
            public string Email { get; set; } = "";
        }
        public class VerifyCodeRequest
        {
            public string Email { get; set; } = "";
            public string Code { get; set; } = "";
        }
        public class SetPasswordRequest
        {
            public string Email { get; set; } = "";
            public string Code { get; set; } = ""; // Código que llegó al correo
            public string NewPassword { get; set; } = "";
        }
        public class ChangePasswordRequest
        {
            public int UserId { get; set; } // Este campo se vuelve redundante si usamos el ID del token
            public string OldPassword { get; set; } = "";
            public string NewPassword { get; set; } = "";
            public string ConfirmPassword { get; set; } = "";
        }
    }
}
