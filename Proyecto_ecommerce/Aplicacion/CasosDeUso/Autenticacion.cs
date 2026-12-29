using System.Security.Cryptography;
using Aplicacion.Correos;
using Aplicacion.Dtos;
using Aplicacion.Puertos.Entrada;
using Aplicacion.Puertos.Salida;
using Dominio.Entidades;
using Dominio.Reglas;

namespace Aplicacion.CasosDeUso
{
    // Registro, inicio de sesión y contraseñas
    public class Autenticacion : IAutenticacion
    {
        private const int MinutosCodigoContrasena = 2;

        private readonly IRepositorioUsuarios _usuarios;
        private readonly IUnidadDeTrabajo _trabajo;
        private readonly IGeneradorDeTokens _tokens;
        private readonly IProtectorDeClaves _claves;
        private readonly IProveedoresExternos _externos;
        private readonly IEmailService _correo;

        public Autenticacion(IRepositorioUsuarios usuarios, IUnidadDeTrabajo trabajo, IGeneradorDeTokens tokens, IProtectorDeClaves claves, IProveedoresExternos externos, IEmailService correo)
        {
            _usuarios = usuarios;
            _trabajo = trabajo;
            _tokens = tokens;
            _claves = claves;
            _externos = externos;
            _correo = correo;
        }

        // REGISTRO ----------------------------------------

        public async Task<bool> RegistrarAsync(RegisterRequest datos)
        {
            var correo = datos.Email.Trim();
            // Ese final de correo es solo para las cuentas de prueba
            if (CuentasDePrueba.EsDePrueba(correo))
                throw new ReglaDeNegocioException("Ese correo está reservado para las cuentas de prueba.");
            Contrasenas.Revisar(datos.Password);

            var usuario = await _usuarios.PorCorreoAsync(correo);
            // Si alguien se registró con ese correo pero nunca lo confirmó, se puede volver a intentar
            if (usuario != null && usuario.EmailConfirmed)
                throw new ReglaDeNegocioException("Ese email ya está registrado.");
            if (usuario == null)
            {
                usuario = new User { Email = correo };
                _usuarios.Agregar(usuario);
            }

            usuario.FirstName = datos.FirstName.Trim();
            usuario.LastName = datos.LastName.Trim();
            usuario.PasswordHash = _claves.Proteger(datos.Password);
            // Quien se registra siempre es cliente
            usuario.Role = "User";

            // Sin una cuenta de correo configurada no hay forma de enviar el código, así que se activa directamente
            if (!_correo.Configurado)
            {
                usuario.EmailConfirmed = true;
                await _trabajo.GuardarAsync();
                return false;
            }

            await EnviarCodigoDeConfirmacionAsync(usuario);
            return true;
        }

        // Revisa el código que llegó al correo y activa la cuenta
        public async Task ConfirmarCorreoAsync(ConfirmEmailRequest datos)
        {
            var usuario = await _usuarios.PorCorreoAsync(datos.Email.Trim());
            if (usuario?.ConfirmationCodeHash == null || usuario.EmailConfirmed)
                throw new ReglaDeNegocioException("No hay una cuenta pendiente de confirmar con ese correo.");
            if (usuario.CodigoVencido(DateTime.UtcNow))
                throw new ReglaDeNegocioException("El código ya no sirve. Pide uno nuevo.");

            if (!_claves.Coincide(datos.Code, usuario.ConfirmationCodeHash))
            {
                usuario.ConfirmationAttempts++;
                await _trabajo.GuardarAsync();
                throw new ReglaDeNegocioException($"Código incorrecto. Te quedan {User.IntentosConfirmacion - usuario.ConfirmationAttempts} intentos.");
            }

            usuario.ConfirmarCorreo();
            await _trabajo.GuardarAsync();
            await EnviarBienvenidaAsync(usuario);
        }

        // Si el correo no tiene una cuenta pendiente no avisa, para no revelar quién está registrado
        public async Task ReenviarCodigoAsync(string correo)
        {
            var usuario = await _usuarios.PorCorreoAsync(correo.Trim());
            if (usuario == null || usuario.EmailConfirmed) return;
            // Se espera un minuto entre códigos, para que nadie llene de mensajes un correo ajeno
            var ultimoEnvio = usuario.ConfirmationExpiresAt?.AddMinutes(-User.MinutosConfirmacion);
            if (ultimoEnvio == null || ultimoEnvio < DateTime.UtcNow.AddMinutes(-1))
                await EnviarCodigoDeConfirmacionAsync(usuario);
        }

        // Crea un código nuevo, guarda su versión cifrada y lo envía
        private async Task EnviarCodigoDeConfirmacionAsync(User usuario)
        {
            var codigo = CodigoDeSeisDigitos();
            usuario.PedirConfirmacion(_claves.Proteger(codigo), DateTime.UtcNow);
            await _trabajo.GuardarAsync();
            await _correo.SendEmailAsync(usuario.Email, "Confirma tu correo en MiSgro",
                PlantillasCorreo.Confirmacion(usuario.FirstName, codigo, User.MinutosConfirmacion));
        }

        private Task EnviarBienvenidaAsync(User usuario) =>
            _correo.SendEmailAsync(usuario.Email, "Bienvenido a MiSgro", PlantillasCorreo.Bienvenida(usuario.FirstName));

        // Se crea con un generador seguro, para que no se pueda adivinar
        private static string CodigoDeSeisDigitos() => RandomNumberGenerator.GetInt32(100000, 1000000).ToString();

        // INICIO DE SESIÓN --------------------------------

        public async Task<ResultadoDeEntrada> EntrarAsync(LoginRequest datos)
        {
            var usuario = await _usuarios.PorCorreoAsync(datos.Email);
            if (usuario == null) return Fallo("Correo no registrado.");
            // Quien entró con Google no tiene una contraseña de la tienda
            if (string.IsNullOrEmpty(usuario.PasswordHash))
                return Fallo("Este correo fue registrado mediante un proveedor social. Por favor, inicia sesión con ese proveedor o define una contraseña local.");
            if (!_claves.Coincide(datos.Password, usuario.PasswordHash)) return Fallo("Credenciales inválidas.");
            // La contraseña es correcta, pero falta confirmar el correo
            if (!usuario.EmailConfirmed)
                return Fallo("Confirma tu correo antes de iniciar sesión.") with { NeedsConfirmation = true };

            return Sesion(usuario);
        }

        // Inicia sesión con los datos de Google o Facebook. Si la persona no tiene cuenta, se la crea
        public async Task<ResultadoDeEntrada> EntrarConProveedorAsync(string proveedor, string? codigo)
        {
            var perfil = string.IsNullOrEmpty(codigo) ? null : await _externos.ConsultarAsync(proveedor, codigo);
            if (perfil == null || CuentasDePrueba.EsDePrueba(perfil.Correo))
                return Fallo($"No se pudo iniciar sesión con {proveedor}.");

            var usuario = await _usuarios.PorCorreoAsync(perfil.Correo);
            if (usuario == null)
            {
                usuario = new User { FirstName = perfil.Nombre, LastName = perfil.Apellido, Email = perfil.Correo, PasswordHash = "", Role = "User", EmailConfirmed = true };
                _usuarios.Agregar(usuario);
                await _trabajo.GuardarAsync();
                // Si Facebook no compartió el correo, no hay a dónde enviar la bienvenida
                if (!usuario.Email.EndsWith(PerfilExterno.DominioSinCorreo)) await EnviarBienvenidaAsync(usuario);
            }
            else if (!usuario.EmailConfirmed)
            {
                // Alguien se registró con este correo sin confirmarlo. El dueño real acaba de demostrar que es suyo:
                // se confirma la cuenta y se borra esa contraseña, porque pudo ponerla otra persona
                usuario.ConfirmarCorreo();
                usuario.PasswordHash = "";
                await _trabajo.GuardarAsync();
            }
            return Sesion(usuario);
        }

        // Rol que tiene la persona en este momento
        public async Task<string?> RolVigenteAsync(int userId)
        {
            var usuario = await _usuarios.ObtenerAsync(userId);
            return usuario == null || usuario.DeletedAt != null ? null : usuario.Role;
        }

        // Lo que recibe la página al iniciar sesión: el token y los datos básicos de la persona
        private ResultadoDeEntrada Sesion(User u) => new(true, _tokens.Crear(u), new DatosDeSesion(u.Id, u.FirstName, u.LastName, u.Email, u.Role));

        private static ResultadoDeEntrada Fallo(string mensaje) => new(false, Message: mensaje);

        // CONTRASEÑA --------------------------------------

        public async Task PedirCodigoDeContrasenaAsync(string correo)
        {
            if (string.IsNullOrEmpty(correo)) throw new ReglaDeNegocioException("Email requerido.");
            // Las cuentas de prueba son compartidas: su contraseña no se cambia
            if (CuentasDePrueba.EsDePrueba(correo)) throw new ReglaDeNegocioException(CuentasDePrueba.MensajeNoCambiar);
            if (await _usuarios.PorCorreoAsync(correo) == null) throw ReglaDeNegocioException.NoEncontrado("No existe usuario con ese correo.");

            var anterior = await _usuarios.CodigoAsync(correo);
            if (anterior != null)
            {
                RevisarBloqueo(anterior);
                _usuarios.Quitar(anterior);
                await _trabajo.GuardarAsync();
            }

            var codigo = new PasswordResetCode { Email = correo, Code = CodigoDeSeisDigitos(), ExpiresAt = DateTime.UtcNow.AddMinutes(MinutosCodigoContrasena) };
            _usuarios.Agregar(codigo);
            await _trabajo.GuardarAsync();
            await _correo.SendEmailAsync(correo, "Código para cambiar contraseña", PlantillasCorreo.CodigoContrasena(codigo.Code));
        }

        // Revisa el código para cambiar la contraseña
        public async Task VerificarCodigoDeContrasenaAsync(VerifyCodeRequest datos)
        {
            if (string.IsNullOrEmpty(datos.Email) || string.IsNullOrEmpty(datos.Code)) throw new ReglaDeNegocioException("Datos inválidos.");
            var guardado = await _usuarios.CodigoAsync(datos.Email)
                ?? throw ReglaDeNegocioException.NoEncontrado("No se ha enviado código a ese correo o ya fue usado/expirado.");

            RevisarBloqueo(guardado);
            await RevisarVencimientoAsync(guardado);
            if (guardado.Code == datos.Code) return; // El código se borra después, al cambiar la contraseña

            guardado.RegistrarFallo(DateTime.UtcNow);
            await _trabajo.GuardarAsync();
            throw new ReglaDeNegocioException(guardado.EstaBloqueado(DateTime.UtcNow)
                ? "Código incorrecto. Demasiados intentos fallidos. Intenta de nuevo en 2 minutos."
                : $"Código incorrecto. Intentos restantes: {guardado.IntentosRestantes}");
        }

        // Cambia la contraseña con el código
        public async Task CambiarContrasenaConCodigoAsync(SetPasswordRequest datos)
        {
            if (string.IsNullOrEmpty(datos.Email) || string.IsNullOrEmpty(datos.NewPassword))
                throw new ReglaDeNegocioException("Datos inválidos para definir/cambiar contraseña.");
            var guardado = await _usuarios.CodigoAsync(datos.Email)
                ?? throw new ReglaDeNegocioException("No se encontró una solicitud de restablecimiento de contraseña válida o el código ya fue usado/expiró. Solicita uno nuevo.");

            await RevisarVencimientoAsync(guardado);
            if (guardado.EstaBloqueado(DateTime.UtcNow))
                throw new ReglaDeNegocioException("La verificación de código está bloqueada debido a demasiados intentos. Solicita uno nuevo después del período de bloqueo.");
            // Vuelve a comprobar el código: sin esto, cualquiera podría cambiar la contraseña de otra persona solo con su correo
            if (guardado.Code != datos.Code)
            {
                guardado.RegistrarFallo(DateTime.UtcNow);
                await _trabajo.GuardarAsync();
                throw new ReglaDeNegocioException("El código no es correcto. Vuelve a verificarlo.");
            }

            var usuario = await _usuarios.PorCorreoAsync(datos.Email) ?? throw ReglaDeNegocioException.NoEncontrado("Usuario no encontrado.");
            Contrasenas.Revisar(datos.NewPassword);
            if (usuario.LastPasswordChangeMethod == "LocalReset" && Contrasenas.HorasQueFaltan(usuario.LastPasswordChange, DateTime.UtcNow) is > 0 and var falta)
                throw new ReglaDeNegocioException($"No puedes cambiar tu contraseña tan seguido usando este método. Espera {falta:F1} horas más.");

            usuario.CambiarContrasena(_claves.Proteger(datos.NewPassword), "LocalReset", DateTime.UtcNow);
            // Recibió el código en su correo, así que queda demostrado que es suyo
            usuario.EmailConfirmed = true;
            _usuarios.Quitar(guardado);
            await _trabajo.GuardarAsync();

            await _correo.SendEmailAsync(datos.Email, "Contraseña actualizada", PlantillasCorreo.Aviso("Contraseña actualizada",
                "Tu contraseña ha sido cambiada con éxito usando el código de verificación. Si no fuiste tú, ponte en contacto con soporte."));
        }

        // Cambia la contraseña desde la cuenta, con la contraseña actual
        public async Task CambiarContrasenaAsync(ChangePasswordRequest datos)
        {
            if (string.IsNullOrEmpty(datos.OldPassword) || string.IsNullOrEmpty(datos.NewPassword) || string.IsNullOrEmpty(datos.ConfirmPassword))
                throw new ReglaDeNegocioException("Datos incompletos para cambiar contraseña.");
            if (datos.NewPassword != datos.ConfirmPassword) throw new ReglaDeNegocioException("Las contraseñas nuevas no coinciden.");

            var usuario = await _usuarios.ObtenerAsync(datos.UserId) ?? throw ReglaDeNegocioException.NoEncontrado("Usuario no encontrado.");
            if (CuentasDePrueba.EsDePrueba(usuario.Email)) throw new ReglaDeNegocioException(CuentasDePrueba.MensajeNoCambiar);
            if (string.IsNullOrEmpty(usuario.PasswordHash))
                throw new ReglaDeNegocioException("Este usuario no tiene una contraseña local definida. Use la opción 'Definir Contraseña Local'.");
            if (!_claves.Coincide(datos.OldPassword, usuario.PasswordHash)) throw new ReglaDeNegocioException("La contraseña actual no coincide.");
            if (usuario.LastPasswordChangeMethod == "AccountChange" && Contrasenas.HorasQueFaltan(usuario.LastPasswordChange, DateTime.UtcNow) is > 0 and var falta)
                throw new ReglaDeNegocioException($"No puedes cambiar tu contraseña tan seguido desde tu cuenta. Espera {falta:F1} horas más.");
            Contrasenas.Revisar(datos.NewPassword, "La contraseña nueva");

            usuario.CambiarContrasena(_claves.Proteger(datos.NewPassword), "AccountChange", DateTime.UtcNow);
            await _trabajo.GuardarAsync();
            await _correo.SendEmailAsync(usuario.Email, "Contraseña actualizada", PlantillasCorreo.Aviso("Contraseña actualizada",
                "Has cambiado tu contraseña exitosamente desde la configuración de tu cuenta. Si no fuiste tú, contáctanos de inmediato."));
        }

        // Avisa si está bloqueado por muchos intentos
        private static void RevisarBloqueo(PasswordResetCode codigo)
        {
            var ahora = DateTime.UtcNow;
            if (codigo.EstaBloqueado(ahora))
                throw new ReglaDeNegocioException($"Demasiados intentos. Intenta de nuevo en {Math.Ceiling((codigo.BlockedUntil!.Value - ahora).TotalSeconds)} segundos.");
        }

        // Avisa si el código ya venció
        private async Task RevisarVencimientoAsync(PasswordResetCode codigo)
        {
            if (!codigo.Vencio(DateTime.UtcNow)) return;
            _usuarios.Quitar(codigo);
            await _trabajo.GuardarAsync();
            throw new ReglaDeNegocioException("El código ha expirado. Por favor, solicita uno nuevo.");
        }
    }
}
