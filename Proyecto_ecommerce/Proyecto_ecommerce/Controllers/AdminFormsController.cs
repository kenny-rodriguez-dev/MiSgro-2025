using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Proyecto_ecommerce.Data;
using Proyecto_ecommerce.Models;
using Microsoft.AspNetCore.Authorization; // Importar para [Authorize]
using Proyecto_ecommerce.Services;

namespace ProyectoEcommerce.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Admin,Supervisor")] // Protección a nivel de controlador
    public class AdminFormsController : ControllerBase
    {
        private readonly AppDbContext _db;
        private readonly PrivacidadDemo _privacidad;

        public AdminFormsController(AppDbContext db, PrivacidadDemo privacidad)
        {
            _db = db;
            _privacidad = privacidad;
        }

        // En la demo, oculta los registros que pertenecen a personas reales y devuelve la lista completa
        private async Task<List<T>> SinDatosReales<T>(List<T> registros, Func<T, int> duenio) where T : class
        {
            var ocultos = await _privacidad.UsuariosOcultos(User);
            foreach (var registro in registros.Where(r => ocultos.Contains(duenio(r))))
                PrivacidadDemo.Ocultar(registro);
            return registros;
        }

        // GET: api/adminforms/orders (devuelve info de shipping/billing/client de las ordenes)
        [HttpGet("orders")]
        public async Task<IActionResult> GetAllOrderForms()
        {
            // Relaciona cada pedido con la persona que lo hizo
            var duenios = await _db.Orders.ToDictionaryAsync(o => o.Id, o => o.UserId);
            var shippings = await SinDatosReales(await _db.OrderShippings.AsNoTracking().ToListAsync(), s => duenios.GetValueOrDefault(s.OrderId));
            var billings = await SinDatosReales(await _db.OrderBillings.AsNoTracking().ToListAsync(), b => duenios.GetValueOrDefault(b.OrderId));
            var clients = await SinDatosReales(await _db.OrderClients.AsNoTracking().ToListAsync(), c => duenios.GetValueOrDefault(c.OrderId));

            var response = new
            {
                Shippings = shippings,
                Billings = billings,
                Clients = clients
            };
            return Ok(response);
        }

        [HttpGet("addresses")]
        public async Task<IActionResult> GetAllAddresses()
        {
            var all = await SinDatosReales(await _db.ShippingAddresses.AsNoTracking().ToListAsync(), d => d.UserId);
            return Ok(all);
        }

        [HttpGet("billing")]
        public async Task<IActionResult> GetAllBilling()
        {
            var all = await SinDatosReales(await _db.BillingDetails.AsNoTracking().ToListAsync(), d => d.UserId);
            return Ok(all);
        }

        [HttpGet("clients")]
        public async Task<IActionResult> GetAllClients()
        {
            var all = await SinDatosReales(await _db.ClientDatas.AsNoTracking().ToListAsync(), d => d.UserId);
            return Ok(all);
        }
    }
}
