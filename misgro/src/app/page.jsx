"use client";

import Link from "next/link";
import { useContext, useEffect, useState } from "react";
import { AuthContext } from "../context/AuthContext";
import ProductList from "../components/ProductList";
import { calcularPrecio } from "../utils/precio";
import API, { urlImagen } from "../services/api";

// Portada de la tienda
export default function HomePage() {
  const { user } = useContext(AuthContext);
  const [productos, setProductos] = useState([]);
  const [categorias, setCategorias] = useState([]); // Cada una con su cantidad de productos y una imagen
  const [descuentoGlobal, setDescuentoGlobal] = useState(0);
  const [cargando, setCargando] = useState(true);

  useEffect(() => {
    cargarPortada();
  }, []);

  async function cargarPortada() {
    try {
      const [resProductos, resCategorias, resAsignaciones, resAjustes] = await Promise.all([
        API.get("/products"),
        API.get("/categories"),
        API.get("/categories/allassignments"), // Qué producto está en qué categoría
        API.get("/settings"),
      ]);
      setProductos(resProductos.data);
      setDescuentoGlobal(resAjustes.data.globalDiscountPercent || 0);

      // Une cada categoría con sus productos y descarta las que están vacías
      const conProductos = resCategorias.data.map((categoria) => {
        const ids = resAsignaciones.data.filter((a) => a.categoryId === categoria.id).map((a) => a.productId);
        const suyos = resProductos.data.filter((p) => ids.includes(p.id));
        return { ...categoria, cantidad: suyos.length, imagen: suyos.find((p) => p.imageUrl)?.imageUrl };
      });
      setCategorias(conProductos.filter((c) => c.cantidad > 0));
    } catch (error) {
      console.error("Error al cargar la portada:", error);
    }
    setCargando(false);
  }

  const disponibles = productos.filter((p) => p.stock > 0);
  // Primero los productos con más descuento
  const ofertas = disponibles
    .filter((p) => calcularPrecio(p, descuentoGlobal).porcentaje > 0)
    .sort((a, b) => calcularPrecio(b, descuentoGlobal).porcentaje - calcularPrecio(a, descuentoGlobal).porcentaje)
    .slice(0, 4);
  // Cuatro productos distintos a las ofertas para el cuadro de la portada
  const destacados = disponibles.filter((p) => !ofertas.includes(p)).slice(-4);

  return (
    <div className="space-y-12 pb-4 sm:space-y-16">
      {/* Portada: mensaje a la izquierda y productos reales a la derecha */}
      <section className="grid overflow-hidden rounded-2xl bg-[#0b3d24] text-white md:grid-cols-2">
        <div className="flex flex-col justify-center p-6 sm:p-10 lg:p-14">
          <h1 className="text-3xl font-bold leading-tight text-balance sm:text-4xl lg:text-5xl">
            Para tu casa, tu escritorio y tu tiempo libre
          </h1>
          <p className="mt-4 max-w-md text-white/85 sm:text-lg">
            Tecnología, hogar, deportes, moda y papelería en una sola tienda.
          </p>
          <div className="mt-7 flex flex-wrap gap-3">
            <Link href="/products" className="btn-primary border-white! bg-white! text-[#0b3d24]! hover:border-rojo! hover:bg-rojo! hover:text-white!">
              Ver productos
            </Link>
            {!user && (
              <Link href="/login" className="btn-secondary border-white/60! text-white! hover:border-rojo!">
                Probar con una cuenta demo
              </Link>
            )}
          </div>
        </div>
        <div className="grid grid-cols-4 md:grid-cols-2 md:grid-rows-2">
          {(cargando || destacados.length < 4 ? [1, 2, 3, 4] : destacados).map((p) =>
            p.id ? (
              <Link key={p.id} href={`/products/${p.id}`} className="group relative aspect-square overflow-hidden md:aspect-auto md:min-h-52" title={p.name}>
                <img
                  src={urlImagen(p.imageUrl)}
                  alt={p.name}
                  className="absolute inset-0 h-full w-full object-cover transition-transform duration-300 group-hover:scale-105"
                />
              </Link>
            ) : (
              <div key={p} className={`aspect-square border border-white/5 bg-white/10 md:aspect-auto md:min-h-52 ${cargando ? "animate-pulse" : ""}`} />
            )
          )}
        </div>
      </section>

      {/* Categorías */}
      {categorias.length > 0 && (
        <section>
          <h2 className="mb-5 text-xl font-bold sm:text-2xl">Compra por categoría</h2>
          <div className="grid grid-cols-2 gap-3 sm:grid-cols-3 sm:gap-5 lg:grid-cols-5">
            {categorias.map((c) => (
              <Link
                key={c.id}
                href={`/products?categoria=${c.id}`}
                className="flex items-center gap-3 rounded-xl border border-borde bg-superficie p-2 transition-colors hover:border-rojo hover:text-rojo"
              >
                <img src={urlImagen(c.imagen)} alt="" className="h-14 w-14 rounded-lg object-cover" />
                <span className="min-w-0">
                  <span className="block truncate text-sm font-semibold sm:text-base">{c.name}</span>
                  <span className="block text-xs text-suave sm:text-sm">
                    {c.cantidad} {c.cantidad === 1 ? "producto" : "productos"}
                  </span>
                </span>
              </Link>
            ))}
          </div>
        </section>
      )}

      {/* Ofertas */}
      {(cargando || ofertas.length > 0) && (
        <section>
          <div className="mb-5 flex items-baseline justify-between gap-4">
            <h2 className="text-xl font-bold sm:text-2xl">En oferta</h2>
            <Link href="/products" className="text-sm font-semibold text-precio transition-colors hover:text-rojo">
              Ver todo el catálogo
            </Link>
          </div>
          <ProductList products={ofertas} descuentoGlobal={descuentoGlobal} cargando={cargando} espacios={4} />
        </section>
      )}

      {/* Aviso de que es una demo, o acceso directo para quien ya entró */}
      <section className="flex flex-col items-start justify-between gap-5 rounded-2xl border border-borde bg-superficie p-6 sm:flex-row sm:items-center sm:p-8">
        {user ? (
          <>
            <div>
              <h2 className="text-lg font-bold sm:text-xl">Hola, {user.firstName}</h2>
              <p className="mt-1 text-suave">
                {user.role === "Admin"
                  ? "Desde el panel puedes cambiar productos, precios y categorías."
                  : user.role === "Supervisor"
                    ? "Desde aquí puedes revisar los pedidos y las métricas de ventas."
                    : "Revisa cómo van tus pedidos o sigue comprando."}
              </p>
            </div>
            <Link
              href={user.role === "Admin" ? "/admin" : user.role === "Supervisor" ? "/admin/orders" : "/miscompras"}
              className="btn-primary shrink-0"
            >
              {user.role === "Admin" ? "Ir al panel" : user.role === "Supervisor" ? "Ver pedidos" : "Mis compras"}
            </Link>
          </>
        ) : (
          <>
            <div>
              <h2 className="text-lg font-bold sm:text-xl">Esta es una tienda de demostración</h2>
              <p className="mt-1 max-w-2xl text-suave">
                Puedes hacer una compra completa sin que se cobre nada. Entra como cliente, supervisor o administrador con un clic.
              </p>
            </div>
            <Link href="/login" className="btn-primary shrink-0">
              Elegir una cuenta
            </Link>
          </>
        )}
      </section>
    </div>
  );
}
