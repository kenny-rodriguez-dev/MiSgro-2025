using Aplicacion.Dtos;
using Aplicacion.Puertos.Salida;
using Dominio.Entidades;
using Infraestructura.Datos;
using Microsoft.EntityFrameworkCore;

namespace Infraestructura.Repositorios
{
    // Consultas de los pedidos
    public class RepositorioPedidos : IRepositorioPedidos
    {
        private readonly AppDbContext _db;

        public RepositorioPedidos(AppDbContext db) => _db = db;

        public Task<List<Order>> ListarAsync(int? userId = null) =>
            _db.Orders.AsNoTracking().Where(o => userId == null || o.UserId == userId).OrderByDescending(o => o.Id).ToListAsync();
        public Task<Order?> ObtenerAsync(int id) => _db.Orders.AsNoTracking().FirstOrDefaultAsync(o => o.Id == id);
        public Task<Order?> ObtenerConUsuarioAsync(int id) => _db.Orders.AsNoTracking().Include(o => o.User).FirstOrDefaultAsync(o => o.Id == id);

        public Task<List<LineaDePedidoDto>> LineasAsync(int id) =>
            _db.OrderItems
                .Where(i => i.OrderId == id)
                .Select(i => new LineaDePedidoDto(i.Id, i.ProductId, i.Product.Name, i.Product.ImageUrl, i.Price, i.Quantity))
                .ToListAsync();

        public async Task<EntregasDto> EntregasAsync(IReadOnlyCollection<int>? pedidos = null)
        {
            var envios = _db.OrderShippings.AsNoTracking();
            var facturas = _db.OrderBillings.AsNoTracking();
            var clientes = _db.OrderClients.AsNoTracking();
            if (pedidos != null)
            {
                var ids = pedidos.ToList();
                envios = envios.Where(x => ids.Contains(x.OrderId));
                facturas = facturas.Where(x => ids.Contains(x.OrderId));
                clientes = clientes.Where(x => ids.Contains(x.OrderId));
            }
            return new EntregasDto(await envios.ToListAsync(), await facturas.ToListAsync(), await clientes.ToListAsync());
        }

        public void Agregar(Order pedido) => _db.Orders.Add(pedido);

        public void Agregar(OrderShipping? envio, OrderBilling? factura, OrderClient? cliente)
        {
            if (envio != null) _db.OrderShippings.Add(envio);
            if (factura != null) _db.OrderBillings.Add(factura);
            if (cliente != null) _db.OrderClients.Add(cliente);
        }

        // Solo cambian si el pedido sigue pendiente: así dos personas no pueden procesarlo a la vez
        public async Task<bool> MarcarEnviadoAsync(int id, string llegada) =>
            await Pendiente(id).ExecuteUpdateAsync(o => o
                .SetProperty(p => p.Status, EstadoPedido.Enviado)
                .SetProperty(p => p.ShippingEta, llegada)) > 0;

        public async Task<bool> MarcarCanceladoAsync(int id, string motivo) =>
            await Pendiente(id).ExecuteUpdateAsync(o => o
                .SetProperty(p => p.Status, EstadoPedido.Cancelado)
                .SetProperty(p => p.CancelReason, motivo)) > 0;

        private IQueryable<Order> Pendiente(int id) => _db.Orders.Where(o => o.Id == id && o.Status == EstadoPedido.Pendiente);

        public Task<bool> TienePendientesAsync(int userId) => _db.Orders.AnyAsync(o => o.UserId == userId && o.Status == EstadoPedido.Pendiente);
        public Task<bool> TienePedidosAsync(int userId) => _db.Orders.AnyAsync(o => o.UserId == userId);
        public Task<bool> ComproAsync(int userId, int productoId) =>
            _db.OrderItems.AnyAsync(i => i.ProductId == productoId && i.Order.UserId == userId && i.Order.Status != EstadoPedido.Cancelado);
    }

    // Consultas del carrito y de los favoritos
    public class RepositorioCarrito : IRepositorioCarrito
    {
        private readonly AppDbContext _db;

        public RepositorioCarrito(AppDbContext db) => _db = db;

        public async Task<List<(Product Producto, int Cantidad)>> ConProductosAsync(int userId)
        {
            var items = await (from c in _db.CartItems.AsNoTracking()
                               join p in _db.Products.AsNoTracking() on c.ProductId equals p.Id
                               where c.UserId == userId
                               orderby p.Id // Siempre en el mismo orden, para que dos compras a la vez no se bloqueen entre sí
                               select new { Producto = p, c.Quantity }).ToListAsync();
            return items.Select(i => (i.Producto, i.Quantity)).ToList();
        }

        public async Task<CartItem?> ObtenerAsync(int userId, int productoId) => await _db.CartItems.FindAsync(userId, productoId);
        public void Agregar(CartItem item) => _db.CartItems.Add(item);
        public void Quitar(CartItem item) => _db.CartItems.Remove(item);
        public Task VaciarAsync(int userId) => _db.CartItems.Where(c => c.UserId == userId).ExecuteDeleteAsync();

        public Task<List<Product>> FavoritosAsync(int userId) =>
            _db.Products.AsNoTracking().Where(p => _db.WishlistItems.Any(w => w.UserId == userId && w.ProductId == p.Id)).ToListAsync();
        public async Task<WishListItem?> FavoritoAsync(int userId, int productoId) => await _db.WishlistItems.FindAsync(userId, productoId);
        public void Agregar(WishListItem favorito) => _db.WishlistItems.Add(favorito);
        public void Quitar(WishListItem favorito) => _db.WishlistItems.Remove(favorito);
    }
}
