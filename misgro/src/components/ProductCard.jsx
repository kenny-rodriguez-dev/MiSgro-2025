"use client";

import { useContext } from "react";
import Link from "next/link";
import FavoriteIcon from "@mui/icons-material/Favorite";
import FavoriteBorderIcon from "@mui/icons-material/FavoriteBorder";
import { AuthContext } from "../context/AuthContext";
import { CartContext } from "../context/CartContext";
import { WishlistContext } from "../context/WishlistContext";
import { useAviso } from "../context/AvisoContext";
import { calcularPrecio } from "../utils/precio";
import { useResumenOpiniones } from "../utils/opiniones";
import { urlImagen } from "../services/api";
import Estrellas from "./Estrellas";
import HtmlSeguro from "./HtmlSeguro";

// Tarjeta de producto. Es la misma en la portada, el catálogo y los productos relacionados
export default function ProductCard({ product, descuentoGlobal = 0 }) {
  const { user } = useContext(AuthContext);
  const { cartItems, addToCart } = useContext(CartContext);
  const { wishlistItems, addToWishlist, removeFromWishlist } = useContext(WishlistContext);
  const { avisar, pedirSesion } = useAviso();

  const enCarrito = cartItems.some((item) => item.id === product.id);
  const enFavoritos = wishlistItems.some((item) => item.id === product.id);
  const agotado = product.stock <= 0;
  const { porcentaje, final } = calcularPrecio(product, descuentoGlobal);
  const opiniones = useResumenOpiniones(product.id);

  const agregarAlCarrito = async () => {
    if (!user) return pedirSesion("Inicia sesión para agregar productos al carrito.");
    await addToCart(product, 1);
    avisar("Producto agregado al carrito.");
  };

  const cambiarFavorito = async () => {
    if (!user) return pedirSesion("Inicia sesión para guardar tus favoritos.");
    if (enFavoritos) {
      await removeFromWishlist(product.id);
      avisar("Producto quitado de favoritos.");
    } else {
      await addToWishlist(product);
      avisar("Producto guardado en favoritos.");
    }
  };

  return (
    <article className="group relative flex flex-col overflow-hidden rounded-xl border border-borde bg-superficie transition-shadow hover:shadow-lg">
      <Link href={`/products/${product.id}`} className="block aspect-square overflow-hidden">
        <img
          src={urlImagen(product.imageUrl)}
          alt=""
          loading="lazy"
          className={`h-full w-full object-cover transition-transform duration-300 group-hover:scale-105 ${agotado ? "opacity-50 grayscale" : ""}`}
        />
      </Link>

      {(porcentaje > 0 || agotado) && (
        <span className={`absolute left-2 top-2 rounded-md px-2 py-1 text-xs font-semibold text-white sm:left-3 sm:top-3 ${agotado ? "bg-gray-700" : "bg-[#d3161d]"}`}>
          {agotado ? "Agotado" : `-${porcentaje}%`}
        </span>
      )}

      <button
        onClick={cambiarFavorito}
        aria-pressed={enFavoritos}
        aria-label={enFavoritos ? `Quitar ${product.name} de favoritos` : `Guardar ${product.name} en favoritos`}
        className="absolute right-2 top-2 flex h-9 w-9 cursor-pointer items-center justify-center rounded-full bg-white text-gray-700 shadow-sm transition-colors hover:text-rojo sm:right-3 sm:top-3"
      >
        {enFavoritos ? <FavoriteIcon fontSize="small" className="text-rojo" /> : <FavoriteBorderIcon fontSize="small" />}
      </button>

      <div className="flex flex-1 flex-col p-3 sm:p-4">
        <h3 className="text-sm font-semibold leading-snug sm:text-base">
          <Link href={`/products/${product.id}`} className="line-clamp-2 transition-colors hover:text-rojo">
            {product.name}
          </Link>
        </h3>
        {product.shortDescription && (
          <HtmlSeguro className="mt-1 line-clamp-2 text-xs text-suave sm:text-sm" html={product.shortDescription} />
        )}
        {opiniones && (
          <p className="mt-2 flex items-center gap-1 text-xs text-suave">
            <Estrellas valor={opiniones.average} />
            <span>({opiniones.count})</span>
          </p>
        )}
        <div className="mt-auto pt-3">
          <p className="flex flex-wrap items-baseline gap-x-2">
            <span className={`text-lg font-bold ${porcentaje > 0 ? "text-precio" : ""}`}>${final.toFixed(2)}</span>
            {porcentaje > 0 && <s className="text-sm text-suave">${product.price.toFixed(2)}</s>}
          </p>
          <button
            onClick={agregarAlCarrito}
            disabled={enCarrito || agotado}
            className="btn-primary mt-3 w-full px-2! py-1.5! text-sm"
          >
            {agotado ? "Sin stock" : enCarrito ? "En el carrito" : "Agregar"}
          </button>
        </div>
      </div>
    </article>
  );
}
