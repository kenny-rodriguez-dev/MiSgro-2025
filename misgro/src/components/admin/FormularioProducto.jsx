"use client";

import { useEffect, useState } from "react";
import { Alert, Box, Button, Card, CardContent, Checkbox, FormControlLabel, TextField, Typography } from "@mui/material";
import ImageIcon from "@mui/icons-material/Image";
import SunEditor from "suneditor-react";
import "suneditor/dist/css/suneditor.min.css";
import API from "../../services/api";
import { mensajeDeError } from "../../utils/errores";

const vacio = { name: "", shortDescription: "", description: "", price: "", stock: "", discountPercent: 0, isDiscountActive: false, imageUrl: "" };

// Crea un producto nuevo o edita el que recibe en "producto"
export default function FormularioProducto({ producto, categorias, categoriasDelProducto, descuentoGlobal, onGuardado, onCancelar }) {
  const [form, setForm] = useState(vacio);
  const [archivo, setArchivo] = useState(null);
  const [elegidas, setElegidas] = useState([]);
  const [error, setError] = useState("");
  const [guardando, setGuardando] = useState(false);

  // Al elegir "Editar" en la tabla, llena el formulario con ese producto
  useEffect(() => {
    setForm(producto ? { ...producto, shortDescription: producto.shortDescription || "" } : vacio);
    setElegidas(categoriasDelProducto);
    setArchivo(null);
    setError("");
  }, [producto]);

  const cambiar = (nombre) => (e) => setForm((f) => ({ ...f, [nombre]: e.target.value }));
  const alternarCategoria = (id) => setElegidas((lista) => (lista.includes(id) ? lista.filter((x) => x !== id) : [...lista, id]));

  const guardar = async (e) => {
    e.preventDefault();
    setError("");
    const imagenNueva = form.imageUrl.trim() !== (producto?.imageUrl || "") ? form.imageUrl.trim() : "";
    if (!producto && !archivo && !imagenNueva) return setError("Agrega una imagen, por dirección o por archivo.");

    const datos = new FormData();
    for (const campo of ["name", "shortDescription", "description", "price", "stock", "discountPercent", "isDiscountActive"]) datos.append(campo, form[campo]);
    // Si se elige un archivo, reemplaza a la dirección escrita
    if (archivo) datos.append("file", archivo);
    else if (imagenNueva) datos.append("imageUrl", imagenNueva);

    setGuardando(true);
    try {
      const res = producto ? await API.put(`/products/${producto.id}`, datos) : await API.post("/products", datos);
      await API.post(`/categories/assign?productId=${producto?.id ?? res.data.id}`, { categoryIds: elegidas });
      if (!producto) {
        setForm(vacio);
        setElegidas([]);
        setArchivo(null);
      }
      onGuardado(producto ? "Producto actualizado." : "Producto creado.");
    } catch (err) {
      setError(mensajeDeError(err));
    }
    setGuardando(false);
  };

  return (
    <Card className="mb-6 mt-4">
      <CardContent>
        <Typography variant="h6" component="h2" fontWeight="bold" mb={2}>
          {producto ? `Editar: ${producto.name}` : "Crear producto"}
        </Typography>
        {error && <Alert severity="error" sx={{ mb: 2 }}>{error}</Alert>}

        <form onSubmit={guardar} className="flex flex-col gap-4">
          <TextField label="Nombre" value={form.name} onChange={cambiar("name")} required slotProps={{ htmlInput: { maxLength: 100 } }} />

          <div>
            <Typography variant="body2" fontWeight="bold" mb={1}>Descripción corta (opcional)</Typography>
            <SunEditor
              setContents={form.shortDescription}
              onChange={(texto) => setForm((f) => ({ ...f, shortDescription: texto }))}
              setOptions={{ buttonList: [["bold", "italic", "underline", "strike"], ["removeFormat", "fontColor"]], height: 80, maxCharCount: 70, charCounter: true }}
            />
          </div>
          <div>
            <Typography variant="body2" fontWeight="bold" mb={1}>Descripción completa</Typography>
            <SunEditor
              setContents={form.description}
              onChange={(texto) => setForm((f) => ({ ...f, description: texto }))}
              setOptions={{ buttonList: [["undo", "redo"], ["bold", "italic", "underline", "strike", "fontColor"], ["align", "list", "fontSize", "formatBlock"], ["link", "removeFormat", "fullScreen"]], height: 200 }}
            />
          </div>

          <div className="grid gap-4 sm:grid-cols-3">
            <TextField label="Precio ($)" type="number" value={form.price} onChange={cambiar("price")} required slotProps={{ htmlInput: { min: 0.01, max: 1000000, step: 0.01 } }} />
            <TextField label="Stock" type="number" value={form.stock} onChange={cambiar("stock")} required slotProps={{ htmlInput: { min: 0, max: 1000000, step: 1 } }} />
            <TextField label="Descuento (%)" type="number" value={form.discountPercent} onChange={cambiar("discountPercent")} disabled={descuentoGlobal > 0} slotProps={{ htmlInput: { min: 0, max: 100, step: 1 } }} />
          </div>
          <FormControlLabel
            label={descuentoGlobal > 0 ? "El descuento global está activo y reemplaza a este" : "Activar el descuento de este producto"}
            control={<Checkbox checked={form.isDiscountActive} disabled={descuentoGlobal > 0} onChange={(e) => setForm((f) => ({ ...f, isDiscountActive: e.target.checked }))} />}
          />

          <TextField label="Dirección de la imagen" value={form.imageUrl} onChange={cambiar("imageUrl")} disabled={Boolean(archivo)} />
          <Box display="flex" flexWrap="wrap" alignItems="center" gap={1}>
            <Button variant="outlined" component="label" startIcon={<ImageIcon />}>
              Subir archivo
              <input hidden type="file" accept="image/*" onChange={(e) => setArchivo(e.target.files?.[0] || null)} />
            </Button>
            {archivo && (
              <>
                <Typography variant="body2">{archivo.name}</Typography>
                <Button color="error" onClick={() => setArchivo(null)}>Quitar archivo</Button>
              </>
            )}
          </Box>

          <fieldset>
            <legend className="text-sm font-bold">Categorías</legend>
            {categorias.map((c) => (
              <FormControlLabel key={c.id} label={c.name} control={<Checkbox checked={elegidas.includes(c.id)} onChange={() => alternarCategoria(c.id)} />} />
            ))}
          </fieldset>

          <Box display="flex" gap={2}>
            <Button type="submit" variant="contained" disabled={guardando}>{guardando ? "Guardando..." : producto ? "Guardar cambios" : "Crear"}</Button>
            {producto && <Button variant="outlined" color="secondary" onClick={onCancelar}>Cancelar</Button>}
          </Box>
        </form>
      </CardContent>
    </Card>
  );
}
