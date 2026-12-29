"use client";

import { Suspense, useContext, useEffect } from "react";
import Link from "next/link";
import { useRouter, useSearchParams } from "next/navigation";
import { AuthContext } from "../../../context/AuthContext";
import Breadcrumb from "../../../components/Breadcrumb";
import DetallePedido from "../../../components/DetallePedido";

// Mensaje de compra terminada
function CompraLista() {
  const { user, loadingAuth } = useContext(AuthContext);
  const router = useRouter();
  const orderId = useSearchParams().get("orderId");

  useEffect(() => {
    if (!loadingAuth && !user) router.replace("/login");
  }, [loadingAuth, user, router]);

  if (!user) return null;
  if (!orderId) return <p className="mt-6 text-center">No hay ningún pedido para mostrar. <Link href="/miscompras" className="underline">Ver mis compras</Link></p>;

  return (
    <div className="mx-auto max-w-5xl">
      <Breadcrumb items={[{ label: "Inicio", href: "/" }, { label: "Mis Compras", href: "/miscompras" }, { label: "Compra lista" }]} />
      <p role="status" className="mt-6 text-2xl font-bold text-precio">¡Gracias por tu compra!</p>
      <p className="mt-1 text-suave">Recibimos tu pedido. Aquí está el detalle.</p>
      <DetallePedido orderId={orderId} volverA="/miscompras" />
    </div>
  );
}

// useSearchParams necesita estar dentro de Suspense para poder compilar la página
export default function PaymentSuccessPage() {
  return (
    <Suspense>
      <CompraLista />
    </Suspense>
  );
}
