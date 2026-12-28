"use client";

import { useContext, useEffect } from "react";
import { useParams, useRouter } from "next/navigation";
import { AuthContext } from "../../../context/AuthContext";
import Breadcrumb from "../../../components/Breadcrumb";
import DetallePedido from "../../../components/DetallePedido";

// Detalle de una compra del cliente
export default function MisComprasDetailPage() {
  const { user, loadingAuth } = useContext(AuthContext);
  const { orderId } = useParams();
  const router = useRouter();

  useEffect(() => {
    if (!loadingAuth && !user) router.push("/login");
  }, [loadingAuth, user, router]);

  if (!user) return null;

  return (
    <div className="mx-auto max-w-5xl">
      <Breadcrumb items={[{ label: "Inicio", href: "/" }, { label: "Mis Compras", href: "/miscompras" }, { label: `Pedido #${orderId}` }]} />
      <DetallePedido orderId={orderId} volverA="/miscompras" />
    </div>
  );
}
