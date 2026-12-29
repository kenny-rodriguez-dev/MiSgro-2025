using Aplicacion.Dtos;
using Aplicacion.Puertos.Entrada;
using Dominio.Entidades;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Proyecto_ecommerce.Controllers
{
    // Datos de la cuenta de cada persona
    [Authorize]
    public class MyAccountController : ControladorBase
    {
        private readonly ICuenta _cuenta;

        public MyAccountController(ICuenta cuenta) => _cuenta = cuenta;

        // PERFIL ------------------------------------------
        // GET: api/MyAccount/profile
        [HttpGet("profile")]
        public async Task<IActionResult> GetProfile() => Ok(await _cuenta.PerfilAsync(Quien.Id));

        // PUT: api/MyAccount/profile
        [HttpPut("profile")]
        public async Task<IActionResult> UpdateProfile([FromBody] ProfileRequest datos)
        {
            await _cuenta.EditarAsync(Quien.Id, datos);
            return Ok("Datos actualizados.");
        }

        // DELETE: api/MyAccount
        // Cada persona solo puede eliminar su propia cuenta: el número sale del token
        [HttpDelete]
        public async Task<IActionResult> DeleteAccount([FromBody] DeleteAccountRequest datos)
        {
            await _cuenta.EliminarAsync(Quien.Id, datos.ConfirmEmail);
            return Ok("Tu cuenta fue eliminada.");
        }

        // DIRECCIONES -------------------------------------
        [HttpGet("addresses")]
        public async Task<IActionResult> GetAddresses(int userId) => Ok(await _cuenta.ListarAsync<ShippingAddress>(userId));

        [HttpPost("addresses/save")]
        public async Task<IActionResult> SaveAddress(int userId, [FromBody] ShippingAddress datos)
        {
            await _cuenta.GuardarAsync(userId, datos, "Límite de 5 direcciones alcanzado.");
            return Ok("Dirección guardada.");
        }

        [HttpDelete("addresses/delete")]
        public async Task<IActionResult> DeleteAddress(int userId, int addressId)
        {
            await _cuenta.BorrarAsync<ShippingAddress>(userId, addressId, "Dirección no encontrada.");
            return Ok("Dirección eliminada.");
        }

        // MÉTODOS DE PAGO ----------------------------------
        [HttpGet("paymentmethods")]
        public async Task<IActionResult> GetPaymentMethods(int userId) => Ok(await _cuenta.ListarAsync<PaymentMethod>(userId));

        [HttpPost("paymentmethods/save")]
        public async Task<IActionResult> SavePaymentMethod(int userId, [FromBody] PaymentMethod datos)
        {
            datos.CreatedAt = DateTime.UtcNow;
            await _cuenta.GuardarAsync(userId, datos, "Límite de 5 métodos de pago alcanzado.");
            return Ok("Método de pago guardado.");
        }

        [HttpDelete("paymentmethods/delete")]
        public async Task<IActionResult> DeletePaymentMethod(int userId, int methodId)
        {
            await _cuenta.BorrarAsync<PaymentMethod>(userId, methodId, "Método de pago no encontrado.");
            return Ok("Método de pago eliminado.");
        }

        // DETALLES DE FACTURACIÓN --------------------------
        [HttpGet("billingdetails")]
        public async Task<IActionResult> GetBillingDetails(int userId) => Ok(await _cuenta.ListarAsync<BillingDetail>(userId));

        [HttpPost("billingdetails/save")]
        public async Task<IActionResult> SaveBillingDetail(int userId, [FromBody] BillingDetail datos)
        {
            await _cuenta.GuardarAsync(userId, datos, "Límite de 5 detalles de facturación alcanzado.");
            return Ok("Detalles de facturación guardados.");
        }

        [HttpDelete("billingdetails/delete")]
        public async Task<IActionResult> DeleteBillingDetail(int userId, int billingId)
        {
            await _cuenta.BorrarAsync<BillingDetail>(userId, billingId, "Detalle de facturación no encontrado.");
            return Ok("Eliminado.");
        }

        // DATOS DEL CLIENTE --------------------------------
        [HttpGet("clientdata")]
        public async Task<IActionResult> GetClientDatas(int userId) => Ok(await _cuenta.ListarAsync<ClientData>(userId));

        [HttpPost("clientdata/save")]
        public async Task<IActionResult> SaveClientData(int userId, [FromBody] ClientData datos)
        {
            await _cuenta.GuardarAsync(userId, datos, "Límite de 5 datos de cliente alcanzado.");
            return Ok("Datos de cliente guardados.");
        }

        [HttpDelete("clientdata/delete")]
        public async Task<IActionResult> DeleteClientData(int userId, int clientDataId)
        {
            await _cuenta.BorrarAsync<ClientData>(userId, clientDataId, "Datos de cliente no encontrados.");
            return Ok("Eliminado.");
        }
    }
}
