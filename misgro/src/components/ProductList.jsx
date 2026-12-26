"use client";

import { useEffect, useState } from "react";
import ProductCard from "./ProductCard";

// Cuadrícula de productos. Mientras cargan, muestra espacios grises del mismo tamaño
export default function ProductList({ products, descuentoGlobal = 0, cargando = false, espacios = 8 }) {
  const [demora, setDemora] = useState(false);

  // Si la carga pasa de 4 segundos, explica por qué: el servidor gratuito se apaga cuando nadie lo usa
  useEffect(() => {
    if (!cargando) return setDemora(false);
    const espera = setTimeout(() => setDemora(true), 4000);
    return () => clearTimeout(espera);
  }, [cargando]);

  return (
    <>
      {demora && (
        <p role="status" className="mb-5 rounded-xl border border-borde bg-superficie px-4 py-3 text-sm sm:text-base">
          El servidor gratuito se está encendiendo. La primera visita puede tardar cerca de un minuto.
        </p>
      )}
      <div className="grid grid-cols-2 gap-3 sm:gap-5 lg:grid-cols-4" aria-busy={cargando}>
        {cargando
          ? Array.from({ length: espacios }, (_, i) => (
              <div key={i} className="overflow-hidden rounded-xl border border-borde bg-superficie">
                <div className="aspect-square animate-pulse bg-borde" />
                <div className="space-y-3 p-4">
                  <div className="h-4 w-3/4 animate-pulse rounded bg-borde" />
                  <div className="h-4 w-1/3 animate-pulse rounded bg-borde" />
                  <div className="h-9 animate-pulse rounded-lg bg-borde" />
                </div>
              </div>
            ))
          : products.map((product) => (
              <ProductCard key={product.id} product={product} descuentoGlobal={descuentoGlobal} />
            ))}
      </div>
    </>
  );
}
