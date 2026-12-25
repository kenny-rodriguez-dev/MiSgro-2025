using MailKit.Net.Smtp;
using MimeKit;
using MimeKit.Text;

public class EmailService
{
    // Aquí se guarda la configuración de la aplicación para poder leer la cuenta y la clave del correo
    private static IConfiguration? _configuration;

    // Program.cs llama a este método una sola vez, cuando arranca la aplicación
    public static void Configurar(IConfiguration configuration) => _configuration = configuration;

    public async Task SendEmailAsync(string to, string subject, string body)
    {
        // Lee la cuenta de Gmail que envía los correos
        var usuario = _configuration?["Email:Usuario"];
        // Lee la contraseña de aplicación de esa cuenta
        var clave = _configuration?["Email:Clave"];
        // Google muestra la contraseña en grupos de 4 letras: quita los espacios para que funcione aunque se pegue así
        if (clave != null) clave = string.Concat(clave.Where(c => !char.IsWhiteSpace(c)));
        // Si falta alguno de los dos datos, avisa en la consola y sale sin enviar, para que la tienda no se caiga
        if (string.IsNullOrWhiteSpace(usuario) || string.IsNullOrWhiteSpace(clave))
        {
            Console.WriteLine("Aviso: no se envió el correo porque faltan Email:Usuario o Email:Clave en la configuración.");
            return;
        }

        // Las cuentas de prueba no tienen un correo real, así que no se les envía nada
        if (Proyecto_ecommerce.Services.CuentasDePrueba.EsDePrueba(to))
            return;

        var email = new MimeMessage();
        email.From.Add(new MailboxAddress("Mi E-commerce", usuario));
        email.To.Add(new MailboxAddress("", to));
        email.Subject = subject;

        // Aquí indicamos que el body es HTML
        email.Body = new TextPart(TextFormat.Html)
        {
            Text = body
        };

        try
        {
            using (var smtp = new SmtpClient())
            {
                // Ajusta a tu host SMTP
                await smtp.ConnectAsync("smtp.gmail.com", 587, false);
                await smtp.AuthenticateAsync(usuario, clave);
                await smtp.SendAsync(email);
                await smtp.DisconnectAsync(true);
            }
        }
        catch (Exception error)
        {
            // Si Gmail falla, la compra o el registro ya quedaron guardados: se anota el error y la tienda sigue funcionando
            Console.WriteLine($"Aviso: no se pudo enviar el correo ({error.GetType().Name}: {error.Message}).");
        }
    }
}
