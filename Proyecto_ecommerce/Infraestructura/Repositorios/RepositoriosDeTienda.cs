using Aplicacion.Dtos;
using Aplicacion.Puertos.Salida;
using Dominio.Entidades;
using Infraestructura.Datos;
using Microsoft.EntityFrameworkCore;

namespace Infraestructura.Repositorios
{
    // Consultas de las opiniones
    public class RepositorioOpiniones : IRepositorioOpiniones
    {
        private readonly AppDbContext _db;

        public RepositorioOpiniones(AppDbContext db) => _db = db;

        // Promedio y cantidad de opiniones de cada producto, para las estrellas del catálogo
        public Task<List<ResumenDeOpinionesDto>> ResumenAsync() =>
            _db.Reviews
                .GroupBy(r => r.ProductId)
                .Select(g => new ResumenDeOpinionesDto(g.Key, g.Average(r => (double)r.Rating), g.Count()))
                .ToListAsync();

        public async Task<List<(Review Opinion, string Nombre, string Apellido)>> DeProductoAsync(int productoId)
        {
            var datos = await (from r in _db.Reviews.AsNoTracking()
                               join u in _db.Users on r.UserId equals u.Id
                               where r.ProductId == productoId
                               orderby r.CreatedAt descending
                               select new { Opinion = r, u.FirstName, u.LastName }).ToListAsync();
            return datos.Select(d => (d.Opinion, d.FirstName, d.LastName)).ToList();
        }

        public Task<bool> YaOpinoAsync(int userId, int productoId) => _db.Reviews.AnyAsync(r => r.ProductId == productoId && r.UserId == userId);
        public Task<List<string>> FotosDeAsync(int userId) =>
            _db.Reviews.Where(r => r.UserId == userId && r.ImageUrl != null).Select(r => r.ImageUrl!).ToListAsync();
        public async Task<Review?> ObtenerAsync(int id) => await _db.Reviews.FindAsync(id);
        public void Agregar(Review opinion) => _db.Reviews.Add(opinion);
        public void Quitar(Review opinion) => _db.Reviews.Remove(opinion);
    }

    // Consultas de los cupones
    public class RepositorioCupones : IRepositorioCupones
    {
        private readonly AppDbContext _db;

        public RepositorioCupones(AppDbContext db) => _db = db;

        public Task<List<Coupon>> ListarAsync() => _db.Coupons.AsNoTracking().OrderByDescending(c => c.Id).ToListAsync();
        public async Task<Coupon?> ObtenerAsync(int id) => await _db.Coupons.FindAsync(id);
        public Task<Coupon?> PorCodigoAsync(string codigo) => _db.Coupons.AsNoTracking().FirstOrDefaultAsync(c => c.Code == codigo);

        public async Task<bool> UsarAsync(int id) =>
            await _db.Coupons
                .Where(c => c.Id == id && c.IsActive && (c.MaxUses == null || c.UsedCount < c.MaxUses))
                .ExecuteUpdateAsync(c => c.SetProperty(x => x.UsedCount, x => x.UsedCount + 1)) > 0;

        public void Agregar(Coupon cupon) => _db.Coupons.Add(cupon);
        public void Quitar(Coupon cupon) => _db.Coupons.Remove(cupon);
    }

    // Consultas de los ajustes y de los impuestos extra
    public class RepositorioAjustes : IRepositorioAjustes
    {
        private readonly AppDbContext _db;

        public RepositorioAjustes(AppDbContext db) => _db = db;

        public Task<Setting?> ObtenerAsync() => _db.Settings.FirstOrDefaultAsync();
        public void Agregar(Setting ajustes) => _db.Settings.Add(ajustes);

        public Task<List<ExtraTax>> ImpuestosAsync() => _db.ExtraTaxes.AsNoTracking().OrderBy(e => e.Id).ToListAsync();
        public async Task<ExtraTax?> ImpuestoAsync(int id) => await _db.ExtraTaxes.FindAsync(id);
        public void Agregar(ExtraTax impuesto) => _db.ExtraTaxes.Add(impuesto);
        public void Quitar(ExtraTax impuesto) => _db.ExtraTaxes.Remove(impuesto);
    }
}
