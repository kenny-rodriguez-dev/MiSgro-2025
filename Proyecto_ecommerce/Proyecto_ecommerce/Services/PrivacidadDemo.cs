using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Proyecto_ecommerce.Data;

namespace Proyecto_ecommerce.Services
{
    // Las cuentas de prueba Supervisor y Admin son públicas: cualquiera puede entrar con ellas.
    // Esta clase evita que desde ahí se vean los datos de las personas reales que se registren en la demo.
    public class PrivacidadDemo
    {
        // Texto que se muestra en lugar de un dato personal
        public const string Oculto = "Oculto en la demo";

        private readonly AppDbContext _db;
        private readonly bool _activa;

        public PrivacidadDemo(AppDbContext db, IConfiguration configuracion)
        {
            _db = db;
            // Usa el mismo interruptor de los datos de prueba: si la tienda no es una demo, el personal ve todo
            _activa = configuracion.GetValue<bool>("DatosDePrueba:Activo");
        }

        // Dice si quien pregunta puede ver los datos personales de ese usuario
        public async Task<bool> PuedeVer(ClaimsPrincipal quien, int userId)
        {
            // Fuera de la demo no se oculta nada, y cada persona siempre puede ver lo suyo
            if (!_activa || EsElMismo(quien, userId)) return true;
            // En la demo, de los demás solo se muestran las cuentas de prueba
            var correo = await _db.Users.Where(u => u.Id == userId).Select(u => u.Email).FirstOrDefaultAsync();
            return CuentasDePrueba.EsDePrueba(correo);
        }

        // Devuelve los números de los usuarios cuyos datos hay que ocultar a quien pregunta
        public async Task<HashSet<int>> UsuariosOcultos(ClaimsPrincipal quien)
        {
            // Fuera de la demo la lista va vacía: no se oculta a nadie
            if (!_activa) return new HashSet<int>();
            var usuarios = await _db.Users.Select(u => new { u.Id, u.Email }).ToListAsync();
            return usuarios
                .Where(u => !CuentasDePrueba.EsDePrueba(u.Email) && !EsElMismo(quien, u.Id))
                .Select(u => u.Id)
                .ToHashSet();
        }

        // Cambia todos los textos de un registro (nombre, dirección, teléfono...) por "Oculto en la demo".
        // Solo afecta a la copia que se va a mostrar: nunca se guarda en la base de datos
        public static void Ocultar(object? registro)
        {
            if (registro == null) return;
            foreach (var dato in registro.GetType().GetProperties())
            {
                // Los números y las fechas se quedan igual; los textos vacíos también
                if (dato.PropertyType == typeof(string) && dato.CanWrite && !string.IsNullOrEmpty((string?)dato.GetValue(registro)))
                    dato.SetValue(registro, Oculto);
            }
        }

        // Compara el número de usuario guardado en el token con el que se pide
        private static bool EsElMismo(ClaimsPrincipal quien, int userId) =>
            quien.FindFirst("userId")?.Value == userId.ToString();
    }
}
