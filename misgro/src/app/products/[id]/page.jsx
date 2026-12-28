"use client";

import { useState, useEffect, useContext } from "react";
import { useParams, useRouter } from "next/navigation";
import API, { urlImagen } from "../../../services/api";
import { CartContext } from "../../../context/CartContext";
import { WishlistContext } from "../../../context/WishlistContext";
import {
  Card,
  CardContent,
  Typography,
  Button,
  TextField,
  Snackbar,
  Alert,
} from "@mui/material";
import Breadcrumb from "../../../components/Breadcrumb";
import ProductList from "../../../components/ProductList";
import Opiniones from "../../../components/Opiniones";
import HtmlSeguro from "../../../components/HtmlSeguro";
import { calcularPrecio } from "../../../utils/precio";
import { useAviso } from "../../../context/AvisoContext";
import { AuthContext } from "../../../context/AuthContext";

// Devuelve la dirección completa de una imagen del producto
const getImageUrl = (img) => urlImagen(img);

export default function ProductDetailPage() {
  const { id } = useParams();
  const router = useRouter();
  const { cartItems, addToCart } = useContext(CartContext);
  const { wishlistItems, addToWishlist, removeFromWishlist } = useContext(WishlistContext);
  const { user } = useContext(AuthContext);
  const { avisar, pedirSesion } = useAviso();

  const isAdmin = user && user.role === "Admin";

  const [product, setProduct] = useState(null);
  const [loading, setLoading] = useState(true);
  const [globalDiscountPercent, setGlobalDiscountPercent] = useState(0);

  // Otros productos de la misma categoría
  const [relacionados, setRelacionados] = useState([]);

  // Para imágenes adicionales
  const [extraImages, setExtraImages] = useState([]);
  const [fileList, setFileList] = useState([]);
  const [urls, setUrls] = useState("");

  // Imagen principal (la que se muestra "grande")
  const [mainImageUrl, setMainImageUrl] = useState("");

  // Snackbar
  const [snackOpen, setSnackOpen] = useState(false);
  const [snackMsg, setSnackMsg] = useState("");
  const [snackType, setSnackType] = useState("info");
  const openSnack = (msg, type = "info") => {
    setSnackMsg(msg);
    setSnackType(type);
    setSnackOpen(true);
  };
  const closeSnack = () => setSnackOpen(false);

  // Al montar:
  useEffect(() => {
    if (!id) return;
    fetchGlobalDiscount();
    fetchProduct(id);
    fetchImages(id);
    fetchRelacionados(id);
  }, [id]);

  // Cargar descuento global
  const fetchGlobalDiscount = async () => {
    try {
      const res = await API.get("/settings");
      setGlobalDiscountPercent(res.data.globalDiscountPercent || 0);
    } catch {
      // Si falla, no saturamos la consola
    }
  };

  // Cargar producto
  const fetchProduct = async (prodId) => {
    setLoading(true);
    try {
      const res = await API.get(`/products/${prodId}`);
      setProduct(res.data);
      // Al obtener, definimos la imagen principal
      setMainImageUrl(res.data.imageUrl || "");
    } catch {
      setProduct(null);
    }
    setLoading(false);
  };

  // Busca la categoría del producto y trae hasta cuatro productos más de ella
  const fetchRelacionados = async (prodId) => {
    try {
      // Devuelve una lista con los números de sus categorías
      const cats = await API.get(`/categories/productcat?productId=${prodId}`);
      if (cats.data.length === 0) return setRelacionados([]);
      const res = await API.get(`/categories/${cats.data[0]}/products`);
      setRelacionados(res.data.filter((p) => String(p.id) !== String(prodId)).slice(0, 4));
    } catch {
      setRelacionados([]);
    }
  };

  // Cargar imágenes adicionales
  const fetchImages = async (prodId) => {
    try {
      const res = await API.get(`/productimages/${prodId}`);
      setExtraImages(res.data);
    } catch {
      setExtraImages([]);
    }
  };

  // En el carrito...
  const isInCart = product && cartItems.some((item) => item.id === product.id);
  // En wishlist...
  const isInWishlist = product && wishlistItems.some((item) => item.id === product.id);
  const outOfStock = product && product.stock <= 0;

  const handleAddToCart = async () => {
    if (!user) return pedirSesion("Inicia sesión para agregar productos al carrito.");
    if (product && !isInCart && !outOfStock) {
      await addToCart(product, 1);
      avisar("Producto agregado al carrito.");
    }
  };

  const handleWishlist = async () => {
    if (!user) return pedirSesion("Inicia sesión para guardar tus favoritos.");
    if (isInWishlist) {
      await removeFromWishlist(product.id);
      avisar("Producto quitado de favoritos.");
    } else {
      await addToWishlist(product);
      avisar("Producto guardado en favoritos.");
    }
  };

  // Precio con el descuento ya aplicado
  const { porcentaje, final: finalPrice } = product
    ? calcularPrecio(product, globalDiscountPercent)
    : { porcentaje: 0, final: 0 };

  // Subir imágenes
  const handleAddImages = async () => {
    if (!isAdmin) {
      openSnack("No tienes permisos de admin.", "error");
      return;
    }
    try {
      const formData = new FormData();
      // Archivos
      if (fileList && fileList.length > 0) {
        for (let i = 0; i < fileList.length; i++) {
          formData.append("file", fileList[i]);
        }
      }
      // URLs (separadas por salto de línea o comas)
      const splitted = urls.split(/\r?\n|,/).map((u) => u.trim()).filter((u) => u);
      splitted.forEach((url) => formData.append("imageUrl", url));

      if ((!fileList || fileList.length === 0) && splitted.length === 0) {
        openSnack("No hay archivos ni URLs que subir.", "warning");
        return;
      }

      await API.post(`/productimages/${id}`, formData, {
        headers: { "Content-Type": "multipart/form-data" },
      });
      openSnack("Imágenes subidas con éxito.", "success");
      setFileList([]);
      setUrls("");
      fetchImages(id);
    } catch {
      openSnack("Error al subir imágenes.", "error");
    }
  };

  // Cancelar la subida de imágenes (limpia archivos y URLs)
  const handleCancelImagesUpload = () => {
    setFileList([]);
    setUrls("");
    openSnack("Se canceló la subida de imágenes.", "info");
  };

  // Borrar una imagen
  const handleDeleteImage = async (imgId) => {
    if (!isAdmin) {
      openSnack("No tienes permisos de admin.", "error");
      return;
    }
    try {
      await API.delete(`/productimages/${id}/${imgId}`);
      openSnack("Imagen eliminada.", "warning");
      fetchImages(id);
    } catch {
      openSnack("Error al eliminar la imagen.", "error");
    }
  };

  // Al hacer clic en una imagen extra => se muestra en el main
  const handleClickExtraImage = (imgUrl) => {
    setMainImageUrl(imgUrl);
  };

  if (loading) {
    return (
      <div className="grid animate-pulse gap-8 md:grid-cols-2" aria-busy="true" aria-label="Cargando producto">
        <div className="aspect-square rounded-2xl bg-borde" />
        <div className="space-y-4 pt-4">
          <div className="h-8 w-3/4 rounded bg-borde" />
          <div className="h-6 w-1/4 rounded bg-borde" />
          <div className="h-24 rounded bg-borde" />
        </div>
      </div>
    );
  }

  if (!product) {
    return (
      <div className="max-w-4xl mx-auto p-4">
        <Breadcrumb
          items={[
            { label: "Inicio", href: "/" },
            { label: "Productos", href: "/products" },
            { label: "Detalle", href: `/products/${id}` },
          ]}
        />
        <Card className="shadow-md">
          <CardContent>
            <Typography variant="h6" fontWeight="bold" mb={2} color="error">
              Producto no encontrado o inexistente.
            </Typography>
            <Button
              variant="outlined"
              color="secondary"
              onClick={() => router.push("/products")}
            >
              Volver a Productos
            </Button>
          </CardContent>
        </Card>

        <Snackbar
          open={snackOpen}
          autoHideDuration={3000}
          onClose={closeSnack}
          anchorOrigin={{ vertical: "top", horizontal: "right" }}
        >
          <Alert onClose={closeSnack} severity={snackType} sx={{ width: "100%" }}>
            {snackMsg}
          </Alert>
        </Snackbar>
      </div>
    );
  }

  return (
    <div>
      <Breadcrumb
        items={[
          { label: "Inicio", href: "/" },
          { label: "Productos", href: "/products" },
          { label: product.name },
        ]}
      />

      <div className="mt-6 grid gap-8 md:grid-cols-2 lg:gap-14">
        {/* Imagen principal y, debajo, las demás imágenes */}
        <div>
          <img
            src={getImageUrl(mainImageUrl)}
            alt={product.name}
            className="aspect-square w-full rounded-2xl border border-borde bg-white object-cover"
          />
          {extraImages.length > 0 && (
            <div className="mt-3 flex flex-wrap gap-3">
              {/* La primera miniatura permite volver a la imagen original */}
              {[{ id: "principal", imageUrl: product.imageUrl }, ...extraImages].map((img) => (
                <div key={img.id} className="relative">
                  <button
                    onClick={() => handleClickExtraImage(img.imageUrl)}
                    aria-label="Ver esta imagen"
                    className={`block h-20 w-20 cursor-pointer overflow-hidden rounded-lg border-2 ${
                      img.imageUrl === mainImageUrl ? "border-verde" : "border-borde"
                    }`}
                  >
                    <img src={getImageUrl(img.imageUrl)} alt="" className="h-full w-full object-cover" />
                  </button>
                  {isAdmin && img.id !== "principal" && (
                    <button
                      onClick={() => handleDeleteImage(img.id)}
                      aria-label="Eliminar imagen"
                      className="absolute -right-2 -top-2 h-6 w-6 cursor-pointer rounded-full bg-[#d3161d] text-xs font-bold text-white"
                    >
                      X
                    </button>
                  )}
                </div>
              ))}
            </div>
          )}
        </div>

        {/* Información y botones de compra */}
        <div className="md:py-4">
          <h1 className="text-2xl font-bold leading-tight break-words sm:text-3xl">{product.name}</h1>
          {product.shortDescription && (
            <HtmlSeguro className="descripcion mt-2 text-suave sm:text-lg" html={product.shortDescription} />
          )}

          <p className="mt-6 flex flex-wrap items-center gap-x-3 gap-y-1">
            <span className={`text-3xl font-bold ${porcentaje > 0 ? "text-precio" : ""}`}>${finalPrice.toFixed(2)}</span>
            {porcentaje > 0 && (
              <>
                <s className="text-lg text-suave">${product.price.toFixed(2)}</s>
                <span className="rounded-md bg-[#d3161d] px-2 py-1 text-sm font-semibold text-white">-{porcentaje}%</span>
              </>
            )}
          </p>
          <p className="mt-2 text-sm text-suave">
            {outOfStock ? "Agotado por ahora" : product.stock <= 5 ? `Últimas ${product.stock} unidades` : `${product.stock} disponibles`}
          </p>

          <div className="mt-6 flex flex-col gap-3 sm:flex-row">
            <button onClick={handleAddToCart} disabled={isInCart || outOfStock} className="btn-primary">
              {outOfStock ? "Sin stock" : isInCart ? "En el carrito" : "Agregar al carrito"}
            </button>
            <button onClick={handleWishlist} aria-pressed={Boolean(isInWishlist)} className="btn-secondary">
              {isInWishlist ? "Quitar de favoritos" : "Guardar en favoritos"}
            </button>
          </div>

          <HtmlSeguro className="descripcion mt-8 border-t border-borde pt-6" html={product.description} />
        </div>
      </div>

      {/* ADMIN: Sección para subir imágenes adicionales */}
      {isAdmin && (
        <div className="mt-12 rounded-xl border border-gray-200 bg-white p-5 text-gray-800">
          <Typography variant="subtitle1" fontWeight="bold" mb={1}>
            Subir Imágenes Adicionales
          </Typography>
          <div className="flex flex-col gap-2 md:flex-row md:items-center">
            <div className="flex-1">
              <TextField
                label="URLs de imagen (una por línea o separadas por coma)"
                multiline
                rows={2}
                value={urls}
                onChange={(e) => setUrls(e.target.value)}
                fullWidth
                variant="outlined"
                sx={{ backgroundColor: "#fff", borderRadius: 1 }}
              />
            </div>
            <div>
              <Button variant="outlined" component="label" sx={{ mx: 2 }}>
                Seleccionar Archivos
                <input
                  hidden
                  multiple
                  type="file"
                  accept="image/*"
                  onChange={(e) => {
                    if (e.target.files) {
                      setFileList(Array.from(e.target.files));
                    }
                  }}
                />
              </Button>
              {fileList.length > 0 && (
                <Typography variant="body2" sx={{ mt: 1 }}>
                  ({fileList.length} archivo(s) seleccionados)
                </Typography>
              )}
            </div>
          </div>
          <div className="flex mt-2 gap-2">
            <Button
              variant="contained"
              color="primary"
              onClick={handleAddImages}
            >
              Subir
            </Button>
            {(fileList.length > 0 || urls.trim() !== "") && (
              <Button
                variant="outlined"
                color="secondary"
                onClick={handleCancelImagesUpload}
              >
                Cancelar
              </Button>
            )}
          </div>
        </div>
      )}

      <Opiniones productId={product.id} />

      {relacionados.length > 0 && (
        <section className="mt-16">
          <h2 className="mb-5 text-xl font-bold sm:text-2xl">También te puede interesar</h2>
          <ProductList products={relacionados} descuentoGlobal={globalDiscountPercent} />
        </section>
      )}

      <Snackbar
        open={snackOpen}
        autoHideDuration={3000}
        onClose={closeSnack}
        anchorOrigin={{ vertical: "top", horizontal: "right" }}
      >
        <Alert onClose={closeSnack} severity={snackType} sx={{ width: "100%" }}>
          {snackMsg}
        </Alert>
      </Snackbar>
    </div>
  );
}
