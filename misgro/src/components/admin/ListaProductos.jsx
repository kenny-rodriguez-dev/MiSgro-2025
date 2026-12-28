"use client";

import { Button, Card, CardContent, TextField, Typography } from "@mui/material";
import Link from "next/link";
import { urlImagen } from "../../services/api";
import { useListaFiltrada } from "../../utils/lista";
import { dinero } from "../../utils/precio";
import Paginacion from "./Paginacion";

// Lista de productos con sus acciones. La misma sirve para computadora y celular
export default function ListaProductos({ productos, nombresDeCategorias, descuentoGlobal, onEditar, onBorrar }) {
  const { visibles, pagina, total, setPagina, busqueda, buscar } = useListaFiltrada(productos);

  const descuento = (p) => (descuentoGlobal > 0 ? `${descuentoGlobal}% (global)` : p.isDiscountActive ? `${p.discountPercent}%` : "sin descuento");

  return (
    <Card className="mb-6">
      <CardContent>
        <Typography variant="h6" component="h2" fontWeight="bold" mb={2}>Productos</Typography>
        <TextField label="Buscar por nombre o número" value={busqueda} onChange={(e) => buscar(e.target.value)} fullWidth />

        <ul className="mt-4 divide-y divide-gray-200">
          {visibles.map((p) => (
            <li key={p.id} className="flex flex-col gap-3 py-4 md:flex-row md:items-center">
              <div className="flex min-w-0 flex-1 items-center gap-4">
                <img src={urlImagen(p.imageUrl)} alt="" className="h-16 w-16 flex-shrink-0 rounded object-cover" />
                <div className="min-w-0">
                  <p className="font-semibold break-words">{p.name}</p>
                  <p className="text-sm text-gray-600">N.º {p.id}, {nombresDeCategorias(p.id)}</p>
                  <p className="text-sm">
                    {dinero(p.price)}, {descuento(p)},{" "}
                    <span className={p.stock <= 5 ? "font-semibold text-red-700" : ""}>{p.stock === 0 ? "agotado" : `${p.stock} en stock`}</span>
                  </p>
                </div>
              </div>
              <div className="flex flex-wrap gap-2">
                <Button onClick={() => onEditar(p)} variant="outlined" size="small">Editar</Button>
                <Button component={Link} href={`/products/${p.id}`} variant="outlined" size="small">Más imágenes</Button>
                <Button onClick={() => onBorrar(p)} variant="outlined" size="small" color="error">Borrar</Button>
              </div>
            </li>
          ))}
          {visibles.length === 0 && <li className="py-6 text-center text-gray-600">No hay productos con esa búsqueda.</li>}
        </ul>
        <Paginacion pagina={pagina} total={total} onCambiar={setPagina} />
      </CardContent>
    </Card>
  );
}
