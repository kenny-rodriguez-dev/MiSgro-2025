"use client";

import { useContext } from "react";
import { useParams } from "next/navigation";
import { AuthContext } from "../../../../context/AuthContext";
import Breadcrumb from "../../../../components/Breadcrumb";
import DetallePedido from "../../../../components/DetallePedido";

// Detalle de un pedido, para el personal de la tienda
export default function OrderDetailPage() {
  const { user, loadingAuth } = useContext(AuthContext);
  const { orderId } = useParams();

  if (loadingAuth) return null;
  if (user?.role !== "Supervisor" && user?.role !== "Admin") return <p className="mt-4 text-center">No tienes permisos.</p>;

  return (
    <div className="mx-auto max-w-5xl">
      <Breadcrumb items={[{ label: "Inicio", href: "/" }, { label: "Pedidos", href: "/admin/orders" }, { label: `Pedido #${orderId}` }]} />
      <DetallePedido orderId={orderId} volverA="/admin/orders" />
    </div>
  );
}
