using Aplicacion.Dtos;
using Aplicacion.Puertos.Entrada;
using Aplicacion.Puertos.Salida;
using Dominio.Reglas;

namespace Aplicacion.CasosDeUso
{
    // EsDemo es el mismo interruptor de los datos de prueba (DatosDePrueba:Activo)
    public record OpcionesDeTienda(bool EsDemo);

    // Las cuentas de prueba Supervisor y Admin son públicas: cualquiera puede entrar con ellas.
    // Esta clase evita que desde ahí se vean los datos de las personas reales que se registren en la demo.
    public class PrivacidadDemo : IPrivacidadDemo
    {
        // Texto que se muestra en lugar de un dato personal
        public const string Oculto = "Oculto en la demo";

        private readonly IRepositorioUsuarios _usuarios;
        private readonly bool _activa;

        public PrivacidadDemo(IRepositorioUsuarios usuarios, OpcionesDeTienda opciones)
        {
            _usuarios = usuarios;
            // Si la tienda no es una demo, el personal ve todo
            _activa = opciones.EsDemo;
        }

        // Dice si quien pregunta puede ver los datos personales de ese usuario
        public async Task<bool> PuedeVerAsync(Persona quien, int userId)
        {
            // Fuera de la demo no se oculta nada, y cada persona siempre puede ver lo suyo
            if (!_activa || quien.Id == userId) return true;
            // En la demo, de los demás solo se muestran las cuentas de prueba
            return CuentasDePrueba.EsDePrueba((await _usuarios.ObtenerAsync(userId))?.Email);
        }

        // Devuelve los números de los usuarios cuyos datos hay que ocultar a quien pregunta
        public async Task<HashSet<int>> UsuariosOcultosAsync(Persona quien)
        {
            // Fuera de la demo la lista va vacía: no se oculta a nadie
            if (!_activa) return new HashSet<int>();
            return (await _usuarios.CorreosAsync())
                .Where(u => u.Key != quien.Id && !CuentasDePrueba.EsDePrueba(u.Value))
                .Select(u => u.Key)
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
    }
}
