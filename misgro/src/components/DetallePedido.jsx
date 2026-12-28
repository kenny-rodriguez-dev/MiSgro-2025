"use client";

import { useEffect, useState } from "react";
import { useRouter } from "next/navigation";
import API, { urlImagen } from "../services/api";
import { useAviso } from "../context/AvisoContext";
import { mensajeDeError } from "../utils/errores";
import { dinero } from "../utils/precio";
import { fechaDelPedido, filasDelPedido } from "../utils/pedido";
import { descargarComprobante } from "../utils/comprobante";

const colorDeEstado = {
  Enviado: "bg-green-100 text-green-800",
  Cancelado: "bg-red-100 text-red-800",
  Pendiente: "bg-yellow-100 text-yellow-800",
};

// Un grupo de datos con su título, por ejemplo la dirección de envío
function Datos({ titulo, filas }) {
  return (
    <section className="rounded-xl border border-borde p-4">
      <h2 className="font-semibold">{titulo}</h2>
      <dl className="mt-2 space-y-1 text-sm">
        {filas.filter(([, valor]) => valor).map(([nombre, valor]) => (
          <div key={nombre}>
            <dt className="inline text-suave">{nombre}: </dt>
            <dd className="inline break-words">{valor}</dd>
          </div>
        ))}
      </dl>
    </section>
  );
}

// Detalle de un pedido. Lo usan el cliente (Mis Compras) y el supervisor (Pedidos)
export default function DetallePedido({ orderId, volverA }) {
  const router = useRouter();
  const { avisar } = useAviso();
  const [pedido, setPedido] = useState(null);
  const [items, setItems] = useState([]);
  const [error, setError] = useState("");

  useEffect(() => {
    // Pide el pedido y sus productos al mismo tiempo
    Promise.all([API.get(`/orders/${orderId}`), API.get(`/orders/${orderId}/items`)])
      .then(([datos, productos]) => {
        setPedido(datos.data);
        setItems(productos.data);
      })
      .catch((err) => setError(mensajeDeError(err, "No se pudo cargar el pedido.")));
  }, [orderId]);

  const descargar = async () => {
    try {
      await descargarComprobante({ ...pedido, items });
    } catch {
      avisar("No se pudo crear el PDF. Intenta de nuevo.", "error");
    }
  };

  if (error) {
    return (
      <div className="mt-6 rounded-xl border border-borde bg-superficie p-10 text-center">
        <p className="font-semibold">{error}</p>
        <button onClick={() => router.push(volverA)} className="btn-primary mt-5">Volver</button>
      </div>
    );
  }
  if (!pedido) return <p className="mt-6 text-center text-suave" role="status">Cargando pedido...</p>;

  const { order, shipping, billing, client } = pedido;

  return (
    <div className="mt-6 rounded-xl border border-borde bg-superficie p-5 sm:p-8">
      <div className="flex flex-wrap items-start justify-between gap-4">
        <div>
          <h1 className="text-xl font-bold sm:text-2xl">Pedido #{order.id}</h1>
          <p className="mt-1 text-sm text-suave">{fechaDelPedido(order)}</p>
          <p className="mt-2 flex flex-wrap items-center gap-2 text-sm">
            <span className={`rounded px-2 py-1 font-medium ${colorDeEstado[order.status] || "bg-gray-100 text-gray-800"}`}>{order.status}</span>
            {order.cancelReason && <span>Motivo: {order.cancelReason}</span>}
            {order.shippingEta && <span>Llegada estimada: {order.shippingEta}</span>}
          </p>
        </div>
        <div className="flex flex-wrap gap-3">
          <button onClick={descargar} className="btn-primary">Descargar comprobante</button>
          <button onClick={() => router.push(volverA)} className="btn-secondary">Volver</button>
        </div>
      </div>

      <ul className="mt-6 divide-y divide-borde border-y border-borde">
        {items.map((i) => (
          <li key={i.id} className="flex items-center gap-4 py-4">
            <img src={urlImagen(i.imageUrl)} alt="" className="h-16 w-16 rounded-lg object-cover" />
            <div className="min-w-0 flex-1">
              <p className="font-medium break-words">{i.name}</p>
              <p className="text-sm text-suave">{i.quantity} x {dinero(i.price)}</p>
            </div>
            <p className="font-semibold">{dinero(i.price * i.quantity)}</p>
          </li>
        ))}
      </ul>

      <dl className="ml-auto mt-4 max-w-sm space-y-2">
        {filasDelPedido(order, items).map(([titulo, monto]) => (
          <div key={titulo} className="flex justify-between gap-4 text-sm">
            <dt className="text-suave">{titulo}</dt>
            <dd>{monto}</dd>
          </div>
        ))}
        <div className="flex justify-between gap-4 border-t border-borde pt-2 text-lg font-bold">
          <dt>Total</dt>
          <dd className="text-precio">{dinero(order.totalAmount)}</dd>
        </div>
      </dl>

      <div className="mt-8 grid gap-4 md:grid-cols-3">
        {client && (
          <Datos titulo="Cliente" filas={[["Nombre", `${client.firstName} ${client.lastName}`], ["Empresa", client.companyName], ["Teléfono", client.phone], ["Correo", client.email], ["Identificación", client.identification], ["Notas", client.orderNotes]]} />
        )}
        {shipping && (
          <Datos titulo="Envío" filas={[["Dirección", shipping.addressLine], ["Ciudad", shipping.city], ["Provincia", shipping.province], ["País", shipping.country], ["Código postal", shipping.postalCode]]} />
        )}
        {billing && (
          <Datos titulo="Facturación" filas={[["Dirección", billing.addressLine1], ["Dirección 2", billing.addressLine2], ["Ciudad", billing.city], ["Provincia", billing.region], ["País", billing.country]]} />
        )}
      </div>
    </div>
  );
}
