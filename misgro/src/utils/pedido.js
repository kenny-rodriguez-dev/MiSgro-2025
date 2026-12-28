import { dinero } from "./precio";

// Convierte el desglose guardado de un pedido en filas de título y monto.
// Lo usan la pantalla de detalle y el comprobante, para que siempre muestren lo mismo
export function filasDelPedido(order, items) {
  const subtotal = order.subtotal ?? items.reduce((suma, i) => suma + i.price * i.quantity, 0);
  const filas = [["Subtotal", dinero(subtotal)]];

  if (order.subtotal == null) {
    // Los pedidos muy antiguos solo guardaron el total
    filas.push(["Impuestos y envío", dinero(order.totalAmount - subtotal)]);
    return filas;
  }

  if (order.discountAmount > 0) filas.push([`Cupón ${order.couponCode}`, `-${dinero(order.discountAmount)}`]);
  filas.push([`IVA (${order.taxRate}%)`, dinero(order.taxAmount)]);
  for (const extra of leerExtras(order.extraTaxesDetail)) {
    filas.push([extra.esPorcentaje ? `${extra.nombre} (${extra.valor}%)` : extra.nombre, dinero(extra.monto)]);
  }
  filas.push(["Envío", dinero(order.shippingCost)]);
  return filas;
}

// Los impuestos extra se guardan como texto JSON
function leerExtras(texto) {
  try {
    return JSON.parse(texto || "[]");
  } catch {
    return [];
  }
}

// La API ya envía la fecha en hora de Ecuador, por eso aquí solo se le da formato
export const fechaCorta = (order) =>
  new Date(order.createdAt).toLocaleString("es-EC", { dateStyle: "short", timeStyle: "short" });

export const fechaDelPedido = (order) =>
  new Date(order.createdAt).toLocaleString("es-EC", { dateStyle: "long", timeStyle: "short" });
