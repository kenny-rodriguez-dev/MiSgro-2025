"use client";

import { useContext, useEffect, useState } from "react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { AuthContext } from "../../context/AuthContext";
import { WishlistContext } from "../../context/WishlistContext";
import Breadcrumb from "../../components/Breadcrumb";
import ProductList from "../../components/ProductList";
import API from "../../services/api";

// Productos favoritos
export default function WishlistPage() {
  const { user, loadingAuth } = useContext(AuthContext);
  const { wishlistItems } = useContext(WishlistContext);
  const router = useRouter();
  const [descuentoGlobal, setDescuentoGlobal] = useState(0);

  // Los favoritos son de cada cuenta: sin sesión, manda a iniciarla
  useEffect(() => {
    if (!loadingAuth && !user) router.replace("/login");
  }, [loadingAuth, user, router]);

  useEffect(() => {
    API.get("/settings").then((res) => setDescuentoGlobal(res.data.globalDiscountPercent || 0)).catch(() => {});
  }, []);

  if (loadingAuth || !user) return null;

  return (
    <section>
      <Breadcrumb items={[{ label: "Inicio", href: "/" }, { label: "Favoritos" }]} />
      <h1 className="mb-6 mt-4 text-2xl font-bold sm:text-3xl">Favoritos</h1>

      {wishlistItems.length === 0 ? (
        <div className="rounded-xl border border-borde bg-superficie p-10 text-center">
          <p className="font-semibold">Todavía no tienes favoritos.</p>
          <p className="mt-1 text-suave">Toca el corazón de un producto para guardarlo aquí.</p>
          <Link href="/products" className="btn-primary mt-5">Ver productos</Link>
        </div>
      ) : (
        <ProductList products={wishlistItems} descuentoGlobal={descuentoGlobal} />
      )}
    </section>
  );
}
