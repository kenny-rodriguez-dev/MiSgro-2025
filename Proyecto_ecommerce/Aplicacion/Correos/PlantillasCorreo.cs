using System.Net;
using Dominio.Entidades;
using Dominio.Reglas;

namespace Aplicacion.Correos
{
    // Arma el contenido de los correos. Todo texto que escribe una persona pasa por Html() para que no se pueda meter código
    public static class PlantillasCorreo
    {
        private const string Verde = "#008540";

        // Convierte símbolos como < y > en texto normal
        private static string Html(string? texto) => WebUtility.HtmlEncode(texto ?? "");

        // Marco común de todos los correos: título arriba, contenido en el centro y pie de página
        private static string Marco(string titulo, string contenido) => $@"
<html>
<head><meta charset='UTF-8'/></head>
<body style='margin:0;padding:0;background:#f5f5f3;font-family:Arial,sans-serif;color:#222;'>
  <div style='max-width:600px;margin:20px auto;background:#fff;border-radius:8px;overflow:hidden;'>
    <div style='background:{Verde};color:#fff;padding:18px;text-align:center;'>
      <h1 style='margin:0;font-size:22px;'>{Html(titulo)}</h1>
    </div>
    <div style='padding:20px;line-height:1.5;'>{contenido}</div>
    <div style='background:#f0f0ee;padding:14px;text-align:center;font-size:13px;color:#666;'>MiSgro, tienda de demostración</div>
  </div>
</body>
</html>";

        // Cada método arma un correo distinto
        public static string Bienvenida(string nombre) => Marco("Bienvenido a MiSgro",
            $"<p>Hola <strong>{Html(nombre)}</strong>, gracias por registrarte.</p><p>Tu cuenta ya está lista para comprar.</p>");

        public static string Confirmacion(string nombre, string codigo, int minutos) => Marco("Confirma tu correo",
            $@"<p>Hola <strong>{Html(nombre)}</strong>, escribe este código en la tienda para activar tu cuenta:</p>
<p style='font-size:30px;letter-spacing:8px;text-align:center;font-weight:bold;color:{Verde};'>{Html(codigo)}</p>
<p>Vence en {minutos} minutos. Si no creaste esta cuenta, ignora este correo.</p>");

        public static string CodigoContrasena(string codigo) => Marco("Cambiar contraseña",
            $@"<p>Tu código de verificación es:</p>
<p style='font-size:30px;letter-spacing:8px;text-align:center;font-weight:bold;color:{Verde};'>{Html(codigo)}</p>
<p>Vence en 2 minutos. Si fallas 5 veces, se bloquea por 2 minutos.</p>");

        public static string Aviso(string titulo, string mensaje) => Marco(titulo, $"<p>{Html(mensaje)}</p>");

        public static string PedidoEnviado(int numero, string llegada) => Marco("Pedido enviado",
            $"<p>El pedido <strong>#{numero}</strong> está en camino.</p><p>Fecha estimada de llegada: <strong>{Html(llegada)}</strong></p>");

        public static string PedidoCancelado(int numero, string motivo) => Marco("Pedido cancelado",
            $"<p>El pedido <strong>#{numero}</strong> fue cancelado.</p><p>Motivo: <strong>{Html(motivo)}</strong></p>");

        // Correo de compra: productos, desglose y datos de entrega
        public static string Compra(string nombre, int numero, DateTime fecha, IEnumerable<LineaDeCompra> lineas, Desglose cuentas, OrderShipping? envio, OrderClient? cliente, string urlApi)
        {
            var filas = string.Concat(lineas.Select(l => $@"
<tr>
  <td style='padding:8px;border-bottom:1px solid #eee;'>{Imagen(l, urlApi)}</td>
  <td style='padding:8px;border-bottom:1px solid #eee;'>{Html(l.Nombre)}</td>
  <td style='padding:8px;border-bottom:1px solid #eee;text-align:center;'>{l.Cantidad}</td>
  <td style='padding:8px;border-bottom:1px solid #eee;text-align:right;'>${l.Precio * l.Cantidad:F2}</td>
</tr>"));

            var resumen = Fila("Subtotal", cuentas.Subtotal);
            if (cuentas.Descuento > 0) resumen += Fila($"Cupón {cuentas.Cupon}", -cuentas.Descuento);
            resumen += Fila($"IVA ({cuentas.TasaIva:0.##}%)", cuentas.Iva);
            foreach (var extra in cuentas.ImpuestosExtra) resumen += Fila(extra.Nombre, extra.Monto);
            resumen += Fila("Envío", cuentas.Envio);
            resumen += $"<tr><td colspan='3' style='padding:8px;text-align:right;'><strong>TOTAL</strong></td><td style='padding:8px;text-align:right;color:{Verde};'><strong>${cuentas.Total:F2}</strong></td></tr>";

            var entrega = envio == null ? "" : $"<h3>Entrega</h3><p>{Html(envio.AddressLine)}, {Html(envio.City)}, {Html(envio.Province)}, {Html(envio.Country)}</p>";
            var datos = cliente == null ? "" : $"<h3>Cliente</h3><p>{Html(cliente.FirstName)} {Html(cliente.LastName)}<br/>{Html(cliente.Phone)}<br/>{Html(cliente.Email)}</p>";

            return Marco("Confirmación de compra", $@"
<p>Hola <strong>{Html(nombre)}</strong>, recibimos tu pedido <strong>#{numero}</strong>.</p>
<p>Fecha: {fecha:dd/MM/yyyy HH:mm} (hora de Ecuador)</p>
<table style='width:100%;border-collapse:collapse;font-size:14px;'>
  <tr style='background:#f5f5f3;'><th></th><th style='padding:8px;text-align:left;'>Producto</th><th>Cant.</th><th style='padding:8px;text-align:right;'>Subtotal</th></tr>
  {filas}{resumen}
</table>
{datos}{entrega}");
        }

        // Una fila del resumen
        private static string Fila(string titulo, decimal monto) =>
            $"<tr><td colspan='3' style='padding:4px 8px;text-align:right;'>{Html(titulo)}</td><td style='padding:4px 8px;text-align:right;'>{(monto < 0 ? "-" : "")}${Math.Abs(monto):F2}</td></tr>";

        // Imagen del producto
        private static string Imagen(LineaDeCompra linea, string urlApi)
        {
            if (string.IsNullOrEmpty(linea.Imagen)) return "";
            var direccion = linea.Imagen.StartsWith("http") ? linea.Imagen : urlApi + linea.Imagen;
            return $"<img src='{Html(direccion)}' alt='' width='56' height='56' style='object-fit:cover;border-radius:6px;'/>";
        }
    }

    // Lo que se necesita de cada producto para el correo
    public record LineaDeCompra(string Nombre, string Imagen, decimal Precio, int Cantidad);
}
