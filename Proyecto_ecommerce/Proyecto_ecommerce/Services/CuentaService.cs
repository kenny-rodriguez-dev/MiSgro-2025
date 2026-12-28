using Microsoft.EntityFrameworkCore;
using Proyecto_ecommerce.Data;

namespace Proyecto_ecommerce.Services
{
    // Cambios que una persona hace sobre su propia cuenta
    public class CuentaService
    {
        private const string MensajeCuentaDePrueba = "Esta es una cuenta de prueba compartida: no se puede modificar.";

        private readonly AppDbContext _db;
        private readonly IWebHostEnvironment _entorno;

        public CuentaService(AppDbContext db, IWebHostEnvironment entorno)
        {
            _db = db;
            _entorno = entorno;
        }

        public async Task EditarAsync(int userId, string nombre, string apellido)
        {
            var usuario = await _db.Users.FindAsync(userId) ?? throw new ReglaDeNegocioException("Usuario no encontrado.");
            if (CuentasDePrueba.EsDePrueba(usuario.Email)) throw new ReglaDeNegocioException(MensajeCuentaDePrueba);
            usuario.FirstName = nombre;
            usuario.LastName = apellido;
            await _db.SaveChangesAsync();
        }

        // Elimina la cuenta. Los pedidos se conservan porque la tienda necesita sus ventas, pero sin ningún dato personal
        public async Task EliminarAsync(int userId, string correoEscrito)
        {
            var usuario = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId) ?? throw new ReglaDeNegocioException("Usuario no encontrado.");
            if (CuentasDePrueba.EsDePrueba(usuario.Email)) throw new ReglaDeNegocioException(MensajeCuentaDePrueba);
            if (!string.Equals(usuario.Email, correoEscrito, StringComparison.OrdinalIgnoreCase))
                throw new ReglaDeNegocioException("El correo no coincide con el de tu cuenta.");
            if (await _db.Orders.AnyAsync(o => o.UserId == userId && o.Status == Models.EstadoPedido.Pendiente))
                throw new ReglaDeNegocioException("Tienes un pedido pendiente. Podrás eliminar tu cuenta cuando se envíe o se cancele.");

            var fotos = await _db.Reviews.Where(r => r.UserId == userId && r.ImageUrl != null).Select(r => r.ImageUrl!).ToListAsync();
            var pedidos = await _db.Orders.Where(o => o.UserId == userId).Select(o => o.Id).ToListAsync();

            var estrategia = _db.Database.CreateExecutionStrategy();
            await estrategia.ExecuteAsync(async () =>
            {
                // O se borra todo, o no se borra nada
                await using var transaccion = await _db.Database.BeginTransactionAsync();

                await _db.CartItems.Where(x => x.UserId == userId).ExecuteDeleteAsync();
                await _db.WishlistItems.Where(x => x.UserId == userId).ExecuteDeleteAsync();
                await _db.ShippingAddresses.Where(x => x.UserId == userId).ExecuteDeleteAsync();
                await _db.BillingDetails.Where(x => x.UserId == userId).ExecuteDeleteAsync();
                await _db.PaymentMethods.Where(x => x.UserId == userId).ExecuteDeleteAsync();
                await _db.ClientDatas.Where(x => x.UserId == userId).ExecuteDeleteAsync();
                await _db.Reviews.Where(x => x.UserId == userId).ExecuteDeleteAsync();
                await _db.PasswordResetCodes.Where(x => x.Email == usuario.Email).ExecuteDeleteAsync();
                await _db.OrderShippings.Where(x => pedidos.Contains(x.OrderId)).ExecuteDeleteAsync();
                await _db.OrderBillings.Where(x => pedidos.Contains(x.OrderId)).ExecuteDeleteAsync();
                await _db.OrderClients.Where(x => pedidos.Contains(x.OrderId)).ExecuteDeleteAsync();

                if (pedidos.Count == 0)
                    await _db.Users.Where(u => u.Id == userId).ExecuteDeleteAsync();
                else
                    // Queda una ficha vacía solo para que los pedidos no se borren
                    await _db.Users.Where(u => u.Id == userId).ExecuteUpdateAsync(u => u
                        .SetProperty(x => x.FirstName, "Cuenta")
                        .SetProperty(x => x.LastName, "eliminada")
                        .SetProperty(x => x.Email, $"eliminada-{userId}@misgro.invalid")
                        .SetProperty(x => x.PasswordHash, "")
                        .SetProperty(x => x.Role, "User")
                        .SetProperty(x => x.DeletedAt, DateTime.UtcNow));

                await transaccion.CommitAsync();
            });

            // Las fotos se borran al final, cuando ya es seguro que la cuenta se eliminó
            foreach (var foto in fotos) ArchivosDeImagen.Borrar(_entorno, foto);
        }
    }
}
