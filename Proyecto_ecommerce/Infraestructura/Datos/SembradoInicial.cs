using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Infraestructura.Datos
{
    // Trabajo que corre en segundo plano cuando arranca la API y prepara la base de datos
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
            var sembrar = _configuracion.GetValue("DatosDePrueba:Activo", false);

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
                    // Si la base es de una versión anterior, le agrega las columnas y tablas nuevas
                    await ActualizacionBase.AplicarAsync(db, cancelar);
                    // Agrega los datos de prueba que falten (se apaga en la configuración)
                    if (sembrar) await DatosDePrueba.SembrarAsync(db, cancelar);

                    _registro.LogInformation("Base de datos lista.");
                    return;
                }
                catch (Exception error) when (!cancelar.IsCancellationRequested)
                {
                    // Si falla, lo anota y espera 15 segundos antes de volver a intentar
                    _registro.LogWarning(error, "No se pudo preparar la base de datos (intento {Intento} de 5).", intento);
                    if (intento < 5) await Task.Delay(TimeSpan.FromSeconds(15), cancelar);
                }
            }
        }
    }
}
