"use client";
import Link from "next/link";
import Image from "next/image";
import GitHubIcon from "@mui/icons-material/GitHub";

// Cada columna del pie de página con sus enlaces
const COLUMNAS = [
  {
    titulo: "Tienda",
    enlaces: [
      { texto: "Inicio", href: "/" },
      { texto: "Productos", href: "/products" },
      { texto: "Carrito", href: "/cart" },
    ],
  },
  {
    titulo: "Tu cuenta",
    enlaces: [
      { texto: "Mis compras", href: "/miscompras" },
      { texto: "Favoritos", href: "/wishlist" },
      { texto: "Política de privacidad", href: "/privacidad" },
    ],
  },
];

// Pie de página
export default function Footer() {
  const claseEnlace = "text-suave transition-colors hover:text-rojo";

  return (
    <footer className="mt-12 border-t border-borde bg-superficie">
      <div className="mx-auto grid max-w-7xl grid-cols-2 gap-8 px-4 py-10 md:grid-cols-4">
        <div className="col-span-2">
          <Link href="/" className="inline-block" aria-label="Ir al inicio">
            <Image src="/logo.png" alt="MiSgro" width={150} height={40} className="h-10 w-auto object-contain" />
          </Link>
          <p className="mt-4 max-w-sm text-suave">
            Tienda de demostración hecha con Next.js y ASP.NET Core. Los productos son de ejemplo y no se realizan cobros.
          </p>
          <a
            href="https://github.com/kenny-rodriguez-dev/MiSgro-2025"
            target="_blank"
            rel="noopener noreferrer"
            className="mt-4 inline-flex items-center gap-2 font-semibold transition-colors hover:text-rojo"
          >
            <GitHubIcon fontSize="small" />
            Ver el código en GitHub
          </a>
        </div>

        {COLUMNAS.map((columna) => (
          <div key={columna.titulo}>
            <h3 className="mb-3 font-semibold">{columna.titulo}</h3>
            <ul className="space-y-2">
              {columna.enlaces.map((enlace) => (
                <li key={enlace.href}>
                  <Link href={enlace.href} className={claseEnlace}>{enlace.texto}</Link>
                </li>
              ))}
            </ul>
          </div>
        ))}
      </div>
      <p className="border-t border-borde py-5 text-center text-sm text-suave">
        © {new Date().getFullYear()} MiSgro
      </p>
    </footer>
  );
}
