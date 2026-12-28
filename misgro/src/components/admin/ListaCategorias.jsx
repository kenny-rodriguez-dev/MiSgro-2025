"use client";

import { useState } from "react";
import { Button, Card, CardContent, TextField, Typography } from "@mui/material";
import API from "../../services/api";
import { useAviso } from "../../context/AvisoContext";
import { mensajeDeError } from "../../utils/errores";
import { useListaFiltrada } from "../../utils/lista";
import Paginacion from "./Paginacion";

const limite = { htmlInput: { maxLength: 30 } };

// Crear, renombrar y borrar categorías
export default function ListaCategorias({ categorias, onCambio, onBorrar }) {
  const { avisar } = useAviso();
  const { visibles, pagina, total, setPagina, busqueda, buscar } = useListaFiltrada(categorias);
  const [nueva, setNueva] = useState("");
  const [editando, setEditando] = useState(null); // Categoría que se está renombrando

  // Ejecuta un cambio en la API y avisa el resultado
  const ejecutar = async (peticion, mensaje) => {
    try {
      await peticion();
      avisar(mensaje);
      onCambio();
      return true;
    } catch (err) {
      avisar(mensajeDeError(err), "error");
      return false;
    }
  };

  const crear = async (e) => {
    e.preventDefault();
    if (await ejecutar(() => API.post("/categories", { name: nueva.trim() }), "Categoría creada.")) setNueva("");
  };

  const renombrar = async (e) => {
    e.preventDefault();
    if (await ejecutar(() => API.put(`/categories/${editando.id}`, { ...editando, name: editando.name.trim() }), "Categoría actualizada.")) setEditando(null);
  };

  return (
    <Card>
      <CardContent>
        <Typography variant="h6" component="h2" fontWeight="bold" mb={2}>Categorías</Typography>
        <form onSubmit={crear} className="mb-4 flex flex-wrap gap-3">
          <TextField size="small" label="Nueva categoría" value={nueva} onChange={(e) => setNueva(e.target.value)} required slotProps={limite} />
          <Button type="submit" variant="contained">Crear</Button>
        </form>
        <TextField label="Buscar por nombre o número" value={busqueda} onChange={(e) => buscar(e.target.value)} fullWidth />

        <ul className="mt-4 divide-y divide-gray-200">
          {visibles.map((c) =>
            editando?.id === c.id ? (
              <li key={c.id} className="py-3">
                <form onSubmit={renombrar} className="flex flex-wrap items-center gap-2">
                  <TextField size="small" label="Nombre" value={editando.name} onChange={(e) => setEditando({ ...editando, name: e.target.value })} required slotProps={limite} />
                  <Button type="submit" variant="contained" size="small">Guardar</Button>
                  <Button size="small" color="inherit" onClick={() => setEditando(null)}>Cancelar</Button>
                </form>
              </li>
            ) : (
              <li key={c.id} className="flex flex-wrap items-center justify-between gap-3 py-3">
                <span>{c.name} <span className="text-sm text-gray-600">N.º {c.id}</span></span>
                <span className="flex gap-2">
                  <Button variant="outlined" size="small" onClick={() => setEditando(c)}>Editar</Button>
                  <Button variant="outlined" size="small" color="error" onClick={() => onBorrar(c)}>Borrar</Button>
                </span>
              </li>
            )
          )}
        </ul>
        <Paginacion pagina={pagina} total={total} onCambiar={setPagina} />
      </CardContent>
    </Card>
  );
}
