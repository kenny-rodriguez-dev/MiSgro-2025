using System.Globalization;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace Proyecto_ecommerce.Services
{
    // Contrato del pago con PayPal. Las pruebas usan uno falso
    public interface IPayPalService
    {
        // Clave pública que necesita el botón de PayPal, o null si no está configurado
        string? ClientId { get; }
        Task<string> CrearOrdenAsync(decimal total);
        // Cobra la orden y devuelve el número de cobro. Falla si el monto no es el esperado
        Task<string> CobrarAsync(string ordenId, decimal totalEsperado);
    }

    // Habla con la API de PayPal en modo de prueba (sandbox): no mueve dinero real
    public class PayPalService : IPayPalService
    {
        private const string Direccion = "https://api-m.sandbox.paypal.com";

        private readonly HttpClient _http;
        private readonly string? _clientId;
        private readonly string? _clave;

        public PayPalService(HttpClient http, IConfiguration configuracion)
        {
            _http = http;
            _clientId = configuracion["PayPal:ClientId"];
            _clave = configuracion["PayPal:Secret"];
        }

        public string? ClientId => string.IsNullOrWhiteSpace(_clientId) || string.IsNullOrWhiteSpace(_clave) ? null : _clientId;

        public async Task<string> CrearOrdenAsync(decimal total)
        {
            var orden = await EnviarAsync(HttpMethod.Post, "/v2/checkout/orders", new
            {
                intent = "CAPTURE",
                purchase_units = new[] { new { amount = new { currency_code = "USD", value = Texto(total) } } },
            });
            return orden.GetProperty("id").GetString()!;
        }

        public async Task<string> CobrarAsync(string ordenId, decimal totalEsperado)
        {
            // Primero revisa el monto: si el carrito cambió después de aprobar el pago, no se cobra
            var ruta = $"/v2/checkout/orders/{Uri.EscapeDataString(ordenId)}";
            var orden = await EnviarAsync(HttpMethod.Get, ruta);
            var monto = orden.GetProperty("purchase_units")[0].GetProperty("amount");
            if (monto.GetProperty("value").GetString() != Texto(totalEsperado) || monto.GetProperty("currency_code").GetString() != "USD")
                throw new ReglaDeNegocioException("El total del carrito cambió. Vuelve a pagar con PayPal.");

            var cobro = await EnviarAsync(HttpMethod.Post, $"{ruta}/capture", new { }, ordenId);
            if (cobro.GetProperty("status").GetString() != "COMPLETED")
                throw new ReglaDeNegocioException("PayPal no completó el pago.");
            return cobro.GetProperty("purchase_units")[0].GetProperty("payments").GetProperty("captures")[0].GetProperty("id").GetString()!;
        }

        // PayPal recibe los montos como texto con punto decimal, por ejemplo "25.90"
        private static string Texto(decimal monto) => monto.ToString("F2", CultureInfo.InvariantCulture);

        private async Task<JsonElement> EnviarAsync(HttpMethod metodo, string ruta, object? cuerpo = null, string? idUnico = null)
        {
            if (ClientId == null) throw new ReglaDeNegocioException("El pago con PayPal no está disponible.");

            using var pedido = new HttpRequestMessage(metodo, Direccion + ruta);
            pedido.Headers.Authorization = new AuthenticationHeaderValue("Bearer", await TokenAsync());
            // Con este número, si la petición se repite PayPal no cobra dos veces
            if (idUnico != null) pedido.Headers.Add("PayPal-Request-Id", idUnico);
            if (cuerpo != null) pedido.Content = new StringContent(JsonSerializer.Serialize(cuerpo), Encoding.UTF8, "application/json");

            using var respuesta = await _http.SendAsync(pedido);
            if (!respuesta.IsSuccessStatusCode) throw new ReglaDeNegocioException("PayPal rechazó el pago. Intenta de nuevo.");
            return await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        }

        // Pide a PayPal un permiso temporal con la clave pública y la secreta
        private async Task<string> TokenAsync()
        {
            using var pedido = new HttpRequestMessage(HttpMethod.Post, Direccion + "/v1/oauth2/token");
            pedido.Headers.Authorization = new AuthenticationHeaderValue("Basic", Convert.ToBase64String(Encoding.UTF8.GetBytes($"{_clientId}:{_clave}")));
            pedido.Content = new FormUrlEncodedContent(new Dictionary<string, string> { ["grant_type"] = "client_credentials" });

            using var respuesta = await _http.SendAsync(pedido);
            if (!respuesta.IsSuccessStatusCode) throw new ReglaDeNegocioException("No se pudo conectar con PayPal.");
            var datos = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
            return datos.GetProperty("access_token").GetString()!;
        }
    }
}
