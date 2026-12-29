using Aplicacion.Dtos;
using Aplicacion.Puertos.Entrada;
using Aplicacion.Puertos.Salida;
using Dominio.Entidades;
using Dominio.Reglas;

namespace Aplicacion.CasosDeUso
{
    // Cambios que una persona hace sobre su propia cuenta
    public class Cuenta : ICuenta
    {
        private const string MensajeCuentaDePrueba = "Esta es una cuenta de prueba compartida: no se puede modificar.";
        // Cuántas direcciones, tarjetas, etc. puede guardar cada persona
        private const int MaximoGuardados = 5;

        private readonly IRepositorioUsuarios _usuarios;
        private readonly IRepositorioDatosDeCliente _datos;
        private readonly IRepositorioPedidos _pedidos;
        private readonly IRepositorioOpiniones _opiniones;
        private readonly IAlmacenDeImagenes _imagenes;
        private readonly IUnidadDeTrabajo _trabajo;

        public Cuenta(IRepositorioUsuarios usuarios, IRepositorioDatosDeCliente datos, IRepositorioPedidos pedidos, IRepositorioOpiniones opiniones, IAlmacenDeImagenes imagenes, IUnidadDeTrabajo trabajo)
        {
            _usuarios = usuarios;
            _datos = datos;
            _pedidos = pedidos;
            _opiniones = opiniones;
            _imagenes = imagenes;
            _trabajo = trabajo;
        }

        // Datos de la persona
        public async Task<PerfilDto> PerfilAsync(int userId)
        {
            var u = await _usuarios.ObtenerAsync(userId) ?? throw ReglaDeNegocioException.NoEncontrado("Usuario no encontrado.");
            return new PerfilDto(u.FirstName, u.LastName, u.Email, u.CreatedAt, u.PasswordHash != "");
        }

        // Cambia el nombre y el apellido
        public async Task EditarAsync(int userId, ProfileRequest datos)
        {
            var usuario = await ObtenerPropiaAsync(userId);
            usuario.FirstName = datos.FirstName.Trim();
            usuario.LastName = datos.LastName.Trim();
            await _trabajo.GuardarAsync();
        }

        // Elimina la cuenta. Los pedidos se conservan porque la tienda necesita sus ventas, pero sin ningún dato personal
        public async Task EliminarAsync(int userId, string correoEscrito)
        {
            var usuario = await ObtenerPropiaAsync(userId);
            var correo = usuario.Email;
            if (!string.Equals(correo, correoEscrito.Trim(), StringComparison.OrdinalIgnoreCase))
                throw new ReglaDeNegocioException("El correo no coincide con el de tu cuenta.");
            if (await _pedidos.TienePendientesAsync(userId))
                throw new ReglaDeNegocioException("Tienes un pedido pendiente. Podrás eliminar tu cuenta cuando se envíe o se cancele.");

            var fotos = await _opiniones.FotosDeAsync(userId);
            await _trabajo.EnTransaccionAsync(async () =>
            {
                await _usuarios.BorrarDatosPersonalesAsync(userId, correo);
                // Si tiene pedidos, queda una ficha vacía solo para que los pedidos no se borren
                if (await _pedidos.TienePedidosAsync(userId)) await _usuarios.DejarAnonimoAsync(userId);
                else await _usuarios.BorrarAsync(userId);
                return true;
            });

            // Las fotos se borran al final, cuando ya es seguro que la cuenta se eliminó
            foreach (var foto in fotos) _imagenes.Borrar(foto);
        }

        private async Task<User> ObtenerPropiaAsync(int userId)
        {
            var usuario = await _usuarios.ObtenerAsync(userId) ?? throw new ReglaDeNegocioException("Usuario no encontrado.");
            if (CuentasDePrueba.EsDePrueba(usuario.Email)) throw new ReglaDeNegocioException(MensajeCuentaDePrueba);
            return usuario;
        }

        // DATOS GUARDADOS: direcciones, métodos de pago, facturación y datos de cliente

        public Task<List<T>> ListarAsync<T>(int userId) where T : class, IDatoDeCliente => _datos.ListarAsync<T>(userId);

        // Guarda un dato, si no llegó al máximo permitido
        public async Task GuardarAsync<T>(int userId, T dato, string mensajeSiHayMuchos) where T : class, IDatoDeCliente
        {
            if (await _usuarios.ObtenerAsync(userId) == null) throw ReglaDeNegocioException.NoEncontrado("Usuario no encontrado.");
            if ((await _datos.ListarAsync<T>(userId)).Count >= MaximoGuardados) throw new ReglaDeNegocioException(mensajeSiHayMuchos);

            dato.Id = 0; // El número lo asigna la base de datos
            dato.UserId = userId;
            _datos.Agregar(dato);
            await _trabajo.GuardarAsync();
        }

        public async Task BorrarAsync<T>(int userId, int id, string mensajeSiNoExiste) where T : class, IDatoDeCliente
        {
            var dato = await _datos.ObtenerAsync<T>(userId, id) ?? throw ReglaDeNegocioException.NoEncontrado(mensajeSiNoExiste);
            _datos.Quitar(dato);
            await _trabajo.GuardarAsync();
        }
    }
}
