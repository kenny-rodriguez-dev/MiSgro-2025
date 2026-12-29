using Aplicacion.Puertos.Salida;
using Dominio.Entidades;
using Infraestructura.Datos;
using Microsoft.EntityFrameworkCore;

namespace Infraestructura.Repositorios
{
    // Consultas de los usuarios
    public class RepositorioUsuarios : IRepositorioUsuarios
    {
        private readonly AppDbContext _db;

        public RepositorioUsuarios(AppDbContext db) => _db = db;

        public async Task<User?> ObtenerAsync(int id) => await _db.Users.FindAsync(id);
        public Task<User?> PorCorreoAsync(string correo) => _db.Users.FirstOrDefaultAsync(u => u.Email == correo);
        public Task<List<User>> ListarAsync() => _db.Users.AsNoTracking().Where(u => u.DeletedAt == null).ToListAsync();
        public Task<Dictionary<int, string>> CorreosAsync() => _db.Users.Select(u => new { u.Id, u.Email }).ToDictionaryAsync(u => u.Id, u => u.Email);
        public void Agregar(User usuario) => _db.Users.Add(usuario);

        public Task<PasswordResetCode?> CodigoAsync(string correo) => _db.PasswordResetCodes.FirstOrDefaultAsync(c => c.Email == correo);
        public void Agregar(PasswordResetCode codigo) => _db.PasswordResetCodes.Add(codigo);
        public void Quitar(PasswordResetCode codigo) => _db.PasswordResetCodes.Remove(codigo);

        // Borra las direcciones, tarjetas y demás datos de la persona
        public async Task BorrarDatosPersonalesAsync(int id, string correo)
        {
            var pedidos = await _db.Orders.Where(o => o.UserId == id).Select(o => o.Id).ToListAsync();

            await _db.CartItems.Where(x => x.UserId == id).ExecuteDeleteAsync();
            await _db.WishlistItems.Where(x => x.UserId == id).ExecuteDeleteAsync();
            await _db.ShippingAddresses.Where(x => x.UserId == id).ExecuteDeleteAsync();
            await _db.BillingDetails.Where(x => x.UserId == id).ExecuteDeleteAsync();
            await _db.PaymentMethods.Where(x => x.UserId == id).ExecuteDeleteAsync();
            await _db.ClientDatas.Where(x => x.UserId == id).ExecuteDeleteAsync();
            await _db.Reviews.Where(x => x.UserId == id).ExecuteDeleteAsync();
            await _db.PasswordResetCodes.Where(x => x.Email == correo).ExecuteDeleteAsync();
            await _db.OrderShippings.Where(x => pedidos.Contains(x.OrderId)).ExecuteDeleteAsync();
            await _db.OrderBillings.Where(x => pedidos.Contains(x.OrderId)).ExecuteDeleteAsync();
            await _db.OrderClients.Where(x => pedidos.Contains(x.OrderId)).ExecuteDeleteAsync();
        }

        public Task BorrarAsync(int id) => _db.Users.Where(u => u.Id == id).ExecuteDeleteAsync();

        // Quita el nombre y el correo, pero deja la ficha para sus pedidos
        public Task DejarAnonimoAsync(int id) => _db.Users.Where(u => u.Id == id).ExecuteUpdateAsync(u => u
            .SetProperty(x => x.FirstName, "Cuenta")
            .SetProperty(x => x.LastName, "eliminada")
            .SetProperty(x => x.Email, $"eliminada-{id}@misgro.invalid")
            .SetProperty(x => x.PasswordHash, "")
            .SetProperty(x => x.Role, "User")
            .SetProperty(x => x.DeletedAt, DateTime.UtcNow));
    }

    // Sirve para direcciones, métodos de pago, facturación y datos de cliente: Set<T>() elige la tabla
    public class RepositorioDatosDeCliente : IRepositorioDatosDeCliente
    {
        private readonly AppDbContext _db;

        public RepositorioDatosDeCliente(AppDbContext db) => _db = db;

        public Task<List<T>> ListarAsync<T>(int userId) where T : class, IDatoDeCliente =>
            _db.Set<T>().AsNoTracking().Where(x => x.UserId == userId).ToListAsync();
        public Task<List<T>> ListarTodosAsync<T>() where T : class, IDatoDeCliente => _db.Set<T>().AsNoTracking().ToListAsync();
        public Task<T?> ObtenerAsync<T>(int userId, int id) where T : class, IDatoDeCliente =>
            _db.Set<T>().FirstOrDefaultAsync(x => x.UserId == userId && x.Id == id);
        public void Agregar<T>(T dato) where T : class, IDatoDeCliente => _db.Set<T>().Add(dato);
        public void Quitar<T>(T dato) where T : class, IDatoDeCliente => _db.Set<T>().Remove(dato);
    }
}
