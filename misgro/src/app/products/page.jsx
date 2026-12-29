"use client";
import { useEffect, useRef, useState } from "react";
import { useRouter, useSearchParams } from "next/navigation";
import API from "../../services/api";
import Breadcrumb from "../../components/Breadcrumb";
import ProductList from "../../components/ProductList";
import { calcularPrecio } from "../../utils/precio";

const POR_PAGINA = 12;

// Catálogo con búsqueda, categorías, orden y páginas
export default function ProductsPage() {
  const router = useRouter();
  const searchParams = useSearchParams();
  // La búsqueda y la categoría van en la dirección, así el enlace se puede compartir
  const termino = searchParams.get("term") || "";
  const categoria = searchParams.get("categoria") || "";

  const [productos, setProductos] = useState([]);
  const [categorias, setCategorias] = useState([]);
  const [descuentoGlobal, setDescuentoGlobal] = useState(0);
  const [orden, setOrden] = useState("");
  const [pagina, setPagina] = useState(1);
  const [cargando, setCargando] = useState(true);
  const [fallo, setFallo] = useState(false);
  const inicioRef = useRef(null);

  // Categorías y descuento: se piden una sola vez
  useEffect(() => {
    API.get("/categories").then((res) => setCategorias(res.data)).catch(() => {});
    API.get("/settings").then((res) => setDescuentoGlobal(res.data.globalDiscountPercent || 0)).catch(() => {});
  }, []);

  // Productos: se piden otra vez cuando cambia la búsqueda o la categoría
  useEffect(() => {
    setPagina(1);
    cargarProductos();
  }, [termino, categoria]);

  async function cargarProductos() {
    setCargando(true);
    setFallo(false);
    try {
      const res = await API.get(termino ? `/products/search?term=${encodeURIComponent(termino)}` : "/products");
      let lista = res.data;
      if (categoria) {
        // Deja solo los productos que están en la categoría elegida
        const resCategoria = await API.get(`/categories/${categoria}/products`);
        const ids = new Set(resCategoria.data.map((p) => p.id));
        lista = lista.filter((p) => ids.has(p.id));
      }
      setProductos(lista);
    } catch (error) {
      console.error("Error al cargar productos:", error);
      setFallo(true);
    }
    setCargando(false);
  }

  function elegirCategoria(id) {
    const parametros = new URLSearchParams();
    if (termino) parametros.set("term", termino);
    if (id) parametros.set("categoria", id);
    router.push(`/products${parametros.size ? `?${parametros}` : ""}`, { scroll: false });
  }

  function irAPagina(numero) {
    setPagina(numero);
    inicioRef.current?.scrollIntoView({ behavior: "smooth", block: "start" });
  }

  // Ordena una copia para no cambiar la lista original
  const precio = (p) => calcularPrecio(p, descuentoGlobal);
  const ordenados = [...productos].sort((a, b) => {
    if (orden === "menor") return precio(a).final - precio(b).final;
    if (orden === "mayor") return precio(b).final - precio(a).final;
    if (orden === "oferta") return precio(b).porcentaje - precio(a).porcentaje;
    return 0;
  });
  const totalPaginas = Math.ceil(ordenados.length / POR_PAGINA);
  const visibles = ordenados.slice((pagina - 1) * POR_PAGINA, pagina * POR_PAGINA);
  const nombreCategoria = categorias.find((c) => String(c.id) === categoria)?.name;

  const claseFiltro = (activo) =>
    `shrink-0 cursor-pointer rounded-full border px-4 py-1.5 text-sm font-medium transition-colors ${
      activo ? "border-verde bg-verde text-white" : "border-borde bg-superficie hover:border-rojo hover:text-rojo"
    }`;
  const clasePagina =
    "h-10 min-w-10 cursor-pointer rounded-lg border border-borde bg-superficie px-3 text-sm font-semibold transition-colors hover:border-rojo hover:text-rojo disabled:cursor-not-allowed disabled:border-borde disabled:text-suave disabled:opacity-50";

  return (
    <section ref={inicioRef} className="scroll-mt-20">
      <Breadcrumb items={[{ label: "Inicio", href: "/" }, { label: "Productos" }]} />

      <h1 className="mt-4 text-2xl font-bold sm:text-3xl">
        {termino ? `Resultados para "${termino}"` : nombreCategoria || "Todos los productos"}
      </h1>

      {/* Filtros. En el celular se deslizan hacia un lado */}
      <div className="mb-6 mt-5 flex flex-col gap-4 lg:flex-row lg:items-center lg:justify-between">
        <div className="-mx-4 flex gap-2 overflow-x-auto px-4 pb-1 lg:mx-0 lg:px-0">
          <button onClick={() => elegirCategoria("")} aria-pressed={!categoria} className={claseFiltro(!categoria)}>
            Todas
          </button>
          {categorias.map((c) => (
            <button
              key={c.id}
              onClick={() => elegirCategoria(c.id)}
              aria-pressed={String(c.id) === categoria}
              className={claseFiltro(String(c.id) === categoria)}
            >
              {c.name}
            </button>
          ))}
        </div>

        <div className="flex items-center justify-between gap-4 text-sm">
          <span className="text-suave" aria-live="polite">
            {!cargando && !fallo && `${productos.length} ${productos.length === 1 ? "producto" : "productos"}`}
          </span>
          <select
            value={orden}
            onChange={(e) => { setOrden(e.target.value); setPagina(1); }}
            aria-label="Ordenar productos"
            className="cursor-pointer rounded-lg border border-borde bg-superficie px-3 py-2 font-medium"
          >
            <option value="">Ordenar por</option>
            <option value="menor">Menor precio</option>
            <option value="mayor">Mayor precio</option>
            <option value="oferta">Mayor descuento</option>
          </select>
        </div>
      </div>

      {fallo ? (
        <div className="rounded-xl border border-borde bg-superficie p-10 text-center">
          <p className="font-semibold">No se pudieron cargar los productos.</p>
          <p className="mt-1 text-suave">El servidor gratuito puede tardar un minuto en encenderse.</p>
          <button onClick={cargarProductos} className="btn-primary mt-5">Intentar otra vez</button>
        </div>
      ) : !cargando && productos.length === 0 ? (
        <div className="rounded-xl border border-borde bg-superficie p-10 text-center">
          <p className="font-semibold">No encontramos productos con esos filtros.</p>
          <p className="mt-1 text-suave">Prueba con otra palabra o mira todo el catálogo.</p>
          <button onClick={() => router.push("/products")} className="btn-primary mt-5">Ver todos los productos</button>
        </div>
      ) : (
        <ProductList products={visibles} descuentoGlobal={descuentoGlobal} cargando={cargando} />
      )}

      {/* Páginas */}
      {!cargando && !fallo && totalPaginas > 1 && (
        <nav aria-label="Páginas del catálogo" className="mt-10 flex flex-wrap justify-center gap-2">
          <button onClick={() => irAPagina(pagina - 1)} disabled={pagina === 1} className={clasePagina}>Anterior</button>
          {Array.from({ length: totalPaginas }, (_, i) => i + 1)
            // Con muchas páginas, muestra la primera, la última y las cercanas a la actual
            .filter((n) => n === 1 || n === totalPaginas || Math.abs(n - pagina) <= 1)
            .map((n, i, lista) => (
              <span key={n} className="flex items-center gap-2">
                {i > 0 && n - lista[i - 1] > 1 && <span className="text-suave">…</span>}
                <button
                  onClick={() => irAPagina(n)}
                  aria-current={n === pagina ? "page" : undefined}
                  className={n === pagina ? "h-10 min-w-10 rounded-lg bg-verde px-3 text-sm font-semibold text-white" : clasePagina}
                >
                  {n}
                </button>
              </span>
            ))}
          <button onClick={() => irAPagina(pagina + 1)} disabled={pagina === totalPaginas} className={clasePagina}>Siguiente</button>
        </nav>
      )}
    </section>
  );
}
