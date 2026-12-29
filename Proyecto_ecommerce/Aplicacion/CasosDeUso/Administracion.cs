using Aplicacion.Dtos;
using Aplicacion.Puertos.Entrada;
using Aplicacion.Puertos.Salida;
using Dominio.Entidades;
using Dominio.Reglas;

namespace Aplicacion.CasosDeUso
{
    // Pantallas del personal: usuarios y datos que llenaron los clientes.
    // En la demo, los datos de las personas reales salen ocultos
    public class Administracion : IAdministracion
    {
        private readonly IRepositorioUsuarios _usuarios;
        private readonly IRepositorioDatosDeCliente _datos;
        private readonly IRepositorioPedidos _pedidos;
        private readonly PrivacidadDemo _privacidad;
        private readonly IUnidadDeTrabajo _trabajo;

        public Administracion(IRepositorioUsuarios usuarios, IRepositorioDatosDeCliente datos, IRepositorioPedidos pedidos, PrivacidadDemo privacidad, IUnidadDeTrabajo trabajo)
        {
            _usuarios = usuarios;
            _datos = datos;
            _pedidos = pedidos;
            _privacidad = privacidad;
            _trabajo = trabajo;
        }

        // Devuelve solo lo que la pantalla necesita: la contraseña cifrada nunca sale de la API
        public async Task<List<UsuarioDto>> UsuariosAsync(Persona quien)
        {
            var ocultos = await _privacidad.UsuariosOcultosAsync(quien);
            return (await _usuarios.ListarAsync()).Select(u => ocultos.Contains(u.Id)
                ? new UsuarioDto(u.Id, "Usuario", $"#{u.Id}", PrivacidadDemo.Oculto, u.Role, u.CreatedAt)
                : new UsuarioDto(u.Id, u.FirstName, u.LastName, u.Email, u.Role, u.CreatedAt)).ToList();
        }

        // Cambia el rol de un usuario
        public async Task<User> CambiarRolAsync(Persona quien, int userId, string rol)
        {
            if (rol is not ("User" or "Supervisor" or "Admin")) throw new ReglaDeNegocioException("Ese rol no existe.");
            var usuario = await _usuarios.ObtenerAsync(userId) ?? throw ReglaDeNegocioException.NoEncontrado("Usuario no encontrado.");
            // Las cuentas de prueba conservan su rol para que el siguiente visitante pueda usarlas
            if (CuentasDePrueba.EsDePrueba(usuario.Email))
                throw new ReglaDeNegocioException("Esta es una cuenta de prueba compartida: su rol no se puede cambiar.");
            // En la demo la cuenta Admin es pública: desde ahí no se cambia el rol de una persona real
            if (!await _privacidad.PuedeVerAsync(quien, userId))
                throw new ReglaDeNegocioException("En la demo no se puede cambiar el rol de una persona real.");

            usuario.Role = rol;
            await _trabajo.GuardarAsync();
            return usuario;
        }

        // Datos de entrega de todos los pedidos
        public async Task<EntregasDto> EntregasAsync(Persona quien)
        {
            // Relaciona cada pedido con la persona que lo hizo
            var duenios = (await _pedidos.ListarAsync()).ToDictionary(p => p.Id, p => p.UserId);
            var entregas = await _pedidos.EntregasAsync();
            var ocultos = await _privacidad.UsuariosOcultosAsync(quien);
            OcultarSi(entregas.Shippings, s => ocultos.Contains(duenios.GetValueOrDefault(s.OrderId)));
            OcultarSi(entregas.Billings, b => ocultos.Contains(duenios.GetValueOrDefault(b.OrderId)));
            OcultarSi(entregas.Clients, c => ocultos.Contains(duenios.GetValueOrDefault(c.OrderId)));
            return entregas;
        }

        // Direcciones, facturación o datos que guardaron los clientes
        public async Task<List<T>> DatosDeClientesAsync<T>(Persona quien) where T : class, IDatoDeCliente
        {
            var datos = await _datos.ListarTodosAsync<T>();
            var ocultos = await _privacidad.UsuariosOcultosAsync(quien);
            OcultarSi(datos, d => ocultos.Contains(d.UserId));
            return datos;
        }

        // Oculta los registros que cumplen la condición
        private static void OcultarSi<T>(List<T> registros, Func<T, bool> condicion) where T : class
        {
            foreach (var registro in registros.Where(condicion)) PrivacidadDemo.Ocultar(registro);
        }
    }
}
