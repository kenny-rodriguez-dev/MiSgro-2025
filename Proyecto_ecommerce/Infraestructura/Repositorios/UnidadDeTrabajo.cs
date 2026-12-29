using Aplicacion.Puertos.Salida;
using Infraestructura.Datos;
using Microsoft.EntityFrameworkCore;

namespace Infraestructura.Repositorios
{
    // Guarda los cambios de varios repositorios juntos
    public class UnidadDeTrabajo : IUnidadDeTrabajo
    {
        private readonly AppDbContext _db;

        public UnidadDeTrabajo(AppDbContext db) => _db = db;

        public Task GuardarAsync() => _db.SaveChangesAsync();

        public Task<T> EnTransaccionAsync<T>(Func<Task<T>> trabajo)
        {
            // La estrategia repite el bloque completo si la conexión con la base se corta un momento
            var estrategia = _db.Database.CreateExecutionStrategy();
            return estrategia.ExecuteAsync(async () =>
            {
                _db.ChangeTracker.Clear();
                await using var transaccion = await _db.Database.BeginTransactionAsync();
                var resultado = await trabajo();
                // Si algo falla antes de llegar aquí, la base deshace todo
                await transaccion.CommitAsync();
                return resultado;
            });
        }
    }
}
