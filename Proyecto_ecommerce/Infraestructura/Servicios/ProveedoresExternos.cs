using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Aplicacion.Dtos;
using Aplicacion.Puertos.Salida;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Infraestructura.Servicios
{
    // Cambia el código que envían Google o Facebook por los datos de la persona
    public class ProveedoresExternos : IProveedoresExternos
    {
        private readonly HttpClient _http;
        private readonly IConfiguration _configuracion;
        private readonly ILogger<ProveedoresExternos> _registro;

        public ProveedoresExternos(HttpClient http, IConfiguration configuracion, ILogger<ProveedoresExternos> registro)
        {
            _http = http;
            _configuracion = configuracion;
            _registro = registro;
        }

        public Task<PerfilExterno?> ConsultarAsync(string proveedor, string codigo) =>
            proveedor == "Google" ? DesdeGoogleAsync(codigo) : DesdeFacebookAsync(codigo);

        private async Task<PerfilExterno?> DesdeGoogleAsync(string codigo)
        {
            if (!TieneClaves("Google", out var id, out var clave, out var regreso)) return null;

            var respuesta = await _http.PostAsync("https://oauth2.googleapis.com/token", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["code"] = codigo,
                ["client_id"] = id,
                ["client_secret"] = clave,
                ["redirect_uri"] = regreso,
                ["grant_type"] = "authorization_code",
            }));
            var token = await LeerTexto(respuesta, "access_token");
            if (token == null) return null;

            using var pedido = new HttpRequestMessage(HttpMethod.Get, "https://www.googleapis.com/oauth2/v2/userinfo");
            pedido.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            var perfil = await LeerJson(await _http.SendAsync(pedido));
            var correo = Texto(perfil, "email");
            // Solo se aceptan correos que Google ya comprobó
            if (correo == null || !perfil!.Value.TryGetProperty("verified_email", out var verificado) || !verificado.GetBoolean()) return null;

            return new PerfilExterno(correo, Texto(perfil, "given_name") ?? Texto(perfil, "name") ?? correo.Split('@')[0], Texto(perfil, "family_name") ?? "");
        }

        private async Task<PerfilExterno?> DesdeFacebookAsync(string codigo)
        {
            if (!TieneClaves("Facebook", out var id, out var clave, out var regreso)) return null;

            var direccion = "https://graph.facebook.com/v16.0/oauth/access_token" +
                $"?client_id={Uri.EscapeDataString(id)}&redirect_uri={Uri.EscapeDataString(regreso)}" +
                $"&client_secret={Uri.EscapeDataString(clave)}&code={Uri.EscapeDataString(codigo)}";
            var token = await LeerTexto(await _http.GetAsync(direccion), "access_token");
            if (token == null) return null;

            var perfil = await LeerJson(await _http.GetAsync($"https://graph.facebook.com/v16.0/me?fields=id,name,email&access_token={Uri.EscapeDataString(token)}"));
            var numero = Texto(perfil, "id");
            if (numero == null) return null;

            var correo = Texto(perfil, "email") ?? numero + PerfilExterno.DominioSinCorreo;
            var nombres = (Texto(perfil, "name") ?? correo.Split('@')[0]).Split(' ', 2);
            return new PerfilExterno(correo, nombres[0], nombres.Length > 1 ? nombres[1] : "");
        }

        // Revisa si Google o Facebook están configurados
        private bool TieneClaves(string proveedor, out string id, out string clave, out string regreso)
        {
            id = _configuracion[$"Authentication:{proveedor}:ClientId"] ?? "";
            clave = _configuracion[$"Authentication:{proveedor}:ClientSecret"] ?? "";
            regreso = _configuracion[$"Authentication:{proveedor}:RedirectUri"] ?? "";
            if (id != "" && clave != "" && regreso != "") return true;
            _registro.LogWarning("Faltan las claves de {Proveedor} en la configuración.", proveedor);
            return false;
        }

        private async Task<JsonElement?> LeerJson(HttpResponseMessage respuesta)
        {
            if (respuesta.IsSuccessStatusCode) return await respuesta.Content.ReadFromJsonAsync<JsonElement>();
            _registro.LogWarning("El proveedor respondió con el código {Codigo}.", (int)respuesta.StatusCode);
            return null;
        }

        private async Task<string?> LeerTexto(HttpResponseMessage respuesta, string campo) => Texto(await LeerJson(respuesta), campo);

        private static string? Texto(JsonElement? datos, string campo) =>
            datos is { } d && d.TryGetProperty(campo, out var valor) ? valor.GetString() : null;
    }
}
