import { useEffect, useState } from "react";
import API from "../services/api";

// La consulta se guarda aquí para no repetirla por cada tarjeta de producto
let consulta = null;

const pedirResumen = () =>
  API.get("/reviews/summary")
    .then((res) => new Map(res.data.map((r) => [r.productId, r])))
    .catch(() => {
      consulta = null; // Si falla, se intentará otra vez
      return new Map();
    });

// Olvida lo guardado, para que el promedio se actualice después de una opinión nueva
export const olvidarResumen = () => {
  consulta = null;
};

// Devuelve el promedio y la cantidad de opiniones de un producto
export function useResumenOpiniones(productId) {
  const [resumen, setResumen] = useState(null);
  useEffect(() => {
    let activo = true;
    consulta ??= pedirResumen();
    consulta.then((mapa) => activo && setResumen(mapa.get(productId) || null));
    return () => {
      activo = false;
    };
  }, [productId]);
  return resumen;
}
