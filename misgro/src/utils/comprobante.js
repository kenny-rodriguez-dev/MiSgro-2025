import { dinero } from "./precio";
import { fechaDelPedido, filasDelPedido } from "./pedido";

// Crea el comprobante del pedido en PDF y lo descarga.
// Las librerías se cargan solo al presionar el botón, para que la página abra más rápido
export async function descargarComprobante({ order, items, client, shipping }) {
  const [{ jsPDF }, { autoTable }] = await Promise.all([import("jspdf"), import("jspdf-autotable")]);
  const pdf = new jsPDF();
  const verde = [0, 133, 64];

  pdf.setFont("helvetica", "bold").setFontSize(22).setTextColor(...verde).text("MiSgro", 14, 20);
  pdf.setFontSize(14).setTextColor(30).text(`Comprobante del pedido #${order.id}`, 14, 30);

  pdf.setFont("helvetica", "normal").setFontSize(10);
  const datos = [`Fecha: ${fechaDelPedido(order)}`, `Estado: ${order.status}`];
  if (order.paymentMethod) datos.push(`Pago: ${order.paymentMethod}${order.paymentReference ? ` (${order.paymentReference})` : " (simulado)"}`);
  if (client) datos.push(`Cliente: ${client.firstName} ${client.lastName}`, `Identificación: ${client.identification}`);
  if (shipping) datos.push(`Entrega: ${shipping.addressLine}, ${shipping.city}, ${shipping.province}, ${shipping.country}`);
  // splitTextToSize parte las líneas largas para que no se salgan de la hoja
  const lineas = datos.flatMap((d) => pdf.splitTextToSize(d, 180));
  pdf.text(lineas, 14, 39);

  autoTable(pdf, {
    startY: 39 + lineas.length * 5,
    head: [["Producto", { content: "Cantidad", styles: { halign: "center" } }, ...["Precio", "Subtotal"].map((content) => ({ content, styles: { halign: "right" } }))]],
    body: items.map((i) => [i.name, i.quantity, dinero(i.price), dinero(i.price * i.quantity)]),
    foot: [...filasDelPedido(order, items), ["TOTAL", dinero(order.totalAmount)]].map(([titulo, monto]) => [
      { content: titulo, colSpan: 3, styles: { halign: "right" } },
      { content: monto, styles: { halign: "right" } },
    ]),
    showFoot: "lastPage",
    headStyles: { fillColor: verde },
    footStyles: { fillColor: [246, 247, 245], textColor: 30 },
    columnStyles: { 1: { halign: "center" }, 2: { halign: "right" }, 3: { halign: "right" } },
  });

  pdf.setFontSize(9).setTextColor(110);
  pdf.text("Tienda de demostración: este documento no es una factura y no tiene validez tributaria.", 14, pdf.lastAutoTable.finalY + 10);
  pdf.save(`MiSgro - pedido ${order.id}.pdf`);
}
