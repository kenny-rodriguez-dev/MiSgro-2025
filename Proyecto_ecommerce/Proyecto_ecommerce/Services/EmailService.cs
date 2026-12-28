using MailKit.Net.Smtp;
using MimeKit;
using MimeKit.Text;

namespace Proyecto_ecommerce.Services
{
    // Contrato del servicio de correo. Las pruebas usan uno falso que no envía nada
    public interface IEmailService
    {
        // true si hay una cuenta de correo configurada
        bool Configurado { get; }
        Task SendEmailAsync(string to, string subject, string body);
    }

    // Envía los correos de la tienda con una cuenta de Gmail
    public class EmailService : IEmailService
    {
        private readonly ILogger<EmailService> _registro;
        private readonly string? _usuario;
        private readonly string? _clave;

        public EmailService(IConfiguration configuracion, ILogger<EmailService> registro)
        {
            _registro = registro;
            _usuario = configuracion["Email:Usuario"];
            // Google muestra la contraseña en grupos de 4 letras: quita los espacios para que funcione aunque se pegue así
            _clave = string.Concat((configuracion["Email:Clave"] ?? "").Where(c => !char.IsWhiteSpace(c)));
        }

        public bool Configurado => !string.IsNullOrWhiteSpace(_usuario) && !string.IsNullOrWhiteSpace(_clave);

        public async Task SendEmailAsync(string to, string subject, string body)
        {
            // Sin cuenta configurada, avisa y sale sin enviar, para que la tienda no se caiga
            if (!Configurado)
            {
                _registro.LogWarning("No se envió el correo porque faltan Email:Usuario o Email:Clave en la configuración.");
                return;
            }

            // Las cuentas de prueba no tienen un correo real, así que no se les envía nada
            if (CuentasDePrueba.EsDePrueba(to)) return;

            var email = new MimeMessage();
            email.From.Add(new MailboxAddress("MiSgro", _usuario));
            email.To.Add(new MailboxAddress("", to));
            email.Subject = subject;
            email.Body = new TextPart(TextFormat.Html) { Text = body };

            try
            {
                using var smtp = new SmtpClient();
                await smtp.ConnectAsync("smtp.gmail.com", 587, false);
                await smtp.AuthenticateAsync(_usuario, _clave);
                await smtp.SendAsync(email);
                await smtp.DisconnectAsync(true);
            }
            catch (Exception error)
            {
                // Si Gmail falla, la compra o el registro ya quedaron guardados: se anota el error y la tienda sigue funcionando
                _registro.LogError(error, "No se pudo enviar el correo.");
            }
        }
    }
}
