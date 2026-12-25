using Microsoft.EntityFrameworkCore;
using Proyecto_ecommerce.Data;

namespace Proyecto_ecommerce.Services
{
    // Trabajo que corre en segundo plano cuando arranca la API y prepara la tienda con datos de prueba
    public class SembradoInicial : BackgroundService
    {
        private readonly IServiceProvider _servicios;
        private readonly IConfiguration _configuracion;
        private readonly ILogger<SembradoInicial> _registro;

        public SembradoInicial(IServiceProvider servicios, IConfiguration configuracion, ILogger<SembradoInicial> registro)
        {
            _servicios = servicios;
            _configuracion = configuracion;
            _registro = registro;
        }

        protected override async Task ExecuteAsync(CancellationToken cancelar)
        {
            // Si los datos de prueba están apagados en la configuración, no hace nada
            if (!_configuracion.GetValue("DatosDePrueba:Activo", false)) return;

            // Hace hasta 5 intentos, por si la base de datos todavía está despertando
            for (var intento = 1; intento <= 5 && !cancelar.IsCancellationRequested; intento++)
            {
                try
                {
                    // Pide una conexión a la base de datos solo para este trabajo
                    using var espacio = _servicios.CreateScope();
                    var db = espacio.ServiceProvider.GetRequiredService<AppDbContext>();

                    // Crea la base de datos y sus tablas si todavía no existen (si ya existen, no toca nada)
                    await db.Database.EnsureCreatedAsync(cancelar);
                    // Agrega los datos de prueba que falten
                    await DatosDePrueba.SembrarAsync(db, cancelar);

                    _registro.LogInformation("Datos de prueba listos.");
                    return;
                }
                catch (Exception error) when (!cancelar.IsCancellationRequested)
                {
                    // Si falla, lo anota y espera 15 segundos antes de volver a intentar
                    _registro.LogWarning(error, "No se pudieron preparar los datos de prueba (intento {Intento} de 5).", intento);
                    if (intento < 5) await Task.Delay(TimeSpan.FromSeconds(15), cancelar);
                }
            }
        }
    }
}
