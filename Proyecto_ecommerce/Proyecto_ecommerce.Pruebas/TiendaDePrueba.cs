using System.Collections.Concurrent;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Aplicacion.Puertos.Salida;
using Dominio.Entidades;
using Dominio.Reglas;
using Infraestructura.Datos;

namespace Proyecto_ecommerce.Pruebas
{
    // Enciende la API completa contra un SQL Server real, con una base nueva que se borra al terminar.
    // Solo se reemplazan el correo y PayPal, para no enviar ni cobrar nada
    public class TiendaDePrueba : WebApplicationFactory<Program>, IAsyncLifetime
    {
        public const string Clave = "Clave2026!";

        public CorreoFalso Correo { get; } = new();
        public PayPalFalso PayPal { get; } = new();

        // Servidor de base de datos. En GitHub Actions se indica con la variable PRUEBAS_SQL; en tu PC usa LocalDB
        public static string Conexion(string baseDeDatos)
        {
            var servidor = Environment.GetEnvironmentVariable("PRUEBAS_SQL") ?? @"Server=(localdb)\MSSQLLocalDB;Trusted_Connection=True;TrustServerCertificate=True";
            return $"{servidor};Database={baseDeDatos}";
        }

        public TiendaDePrueba()
        {
            Environment.SetEnvironmentVariable("ConnectionStrings__DefaultConnection", Conexion($"MiSgro_Pruebas_{Guid.NewGuid():N}"));
            Environment.SetEnvironmentVariable("DatosDePrueba__Activo", "true");
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Development");
            builder.ConfigureServices(servicios =>
            {
                servicios.RemoveAll<IEmailService>();
                servicios.AddSingleton<IEmailService>(Correo);
                servicios.RemoveAll<IPayPalService>();
                servicios.AddSingleton<IPayPalService>(PayPal);
            });
        }

        // Espera a que la API termine de crear la base y los datos de prueba
        public async Task InitializeAsync()
        {
            using var _ = CreateClient();
            for (var intento = 0; intento < 60; intento++)
            {
                try
                {
                    if (await Consultar(db => db.Reviews.AnyAsync())) return;
                }
                catch { /* La base todavía no existe */ }
                await Task.Delay(1000);
            }
            throw new TimeoutException("La base de datos de prueba no quedó lista.");
        }

        async Task IAsyncLifetime.DisposeAsync()
        {
            await Consultar(db => db.Database.EnsureDeletedAsync());
            await base.DisposeAsync();
        }

        public async Task<T> Consultar<T>(Func<AppDbContext, Task<T>> consulta)
        {
            using var espacio = Services.CreateScope();
            return await consulta(espacio.ServiceProvider.GetRequiredService<AppDbContext>());
        }

        // Crea un producto solo para una prueba, así las pruebas no se estorban entre sí
        public Task<Product> NuevoProducto(decimal precio, int stock) => Consultar(async db =>
        {
            var producto = new Product { Name = $"Producto {Guid.NewGuid():N}", Description = "", ImageUrl = "", Price = precio, Stock = stock };
            db.Products.Add(producto);
            await db.SaveChangesAsync();
            return producto;
        });

        // Crea un cliente ya confirmado y devuelve una conexión con su sesión iniciada
        public async Task<(HttpClient Http, int Id, string Correo)> NuevoCliente()
        {
            var correo = $"{Guid.NewGuid():N}@ejemplo.com";
            var id = await Consultar(async db =>
            {
                var usuario = new User { FirstName = "Ana", LastName = "Prueba", Email = correo, PasswordHash = BCrypt.Net.BCrypt.HashPassword(Clave, 4), EmailConfirmed = true };
                db.Users.Add(usuario);
                await db.SaveChangesAsync();
                return usuario.Id;
            });
            return (await Entrar(correo, Clave), id, correo);
        }

        public Task<HttpClient> EntrarComo(string rol) => Entrar($"{rol}@misgro.test", DatosDePrueba.Clave);

        public async Task<HttpClient> Entrar(string correo, string clave)
        {
            var http = CreateClient();
            var respuesta = await http.PostAsJsonAsync("/api/auth/login", new { email = correo, password = clave });
            respuesta.EnsureSuccessStatusCode();
            var datos = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
            http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", datos.GetProperty("token").GetString());
            return http;
        }
    }

    // Guarda los correos en una lista en vez de enviarlos
    public class CorreoFalso : IEmailService
    {
        public ConcurrentQueue<(string Para, string Asunto, string Contenido)> Enviados { get; } = new();
        public bool Configurado => true;
        public Task SendEmailAsync(string to, string subject, string body)
        {
            Enviados.Enqueue((to, subject, body));
            return Task.CompletedTask;
        }
    }

    // Simula PayPal. Con Rechazar = true, el cobro falla
    public class PayPalFalso : IPayPalService
    {
        public bool Rechazar { get; set; }
        public string? ClientId => "prueba";
        public Task<string> CrearOrdenAsync(decimal total) => Task.FromResult("ORDEN-1");
        public Task<string> CobrarAsync(string ordenId, decimal totalEsperado) =>
            Rechazar ? throw new ReglaDeNegocioException("PayPal rechazó el pago.") : Task.FromResult("COBRO-1");
    }

    // Todas las clases de prueba con este nombre comparten la misma tienda encendida
    [CollectionDefinition("Tienda")]
    public class ColeccionTienda : ICollectionFixture<TiendaDePrueba> { }
}
