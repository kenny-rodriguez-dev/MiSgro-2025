"use client";

import { useContext, useEffect, useState } from "react";
import { Button, Dialog, DialogActions, DialogContent, DialogTitle, Typography } from "@mui/material";
import Link from "next/link";
import API from "../../services/api";
import { AuthContext } from "../../context/AuthContext";
import { useAviso } from "../../context/AvisoContext";
import { mensajeDeError } from "../../utils/errores";
import Breadcrumb from "../../components/Breadcrumb";
import FormularioProducto from "../../components/admin/FormularioProducto";
import ListaProductos from "../../components/admin/ListaProductos";
import ListaCategorias from "../../components/admin/ListaCategorias";

const secciones = [
  ["/admin/coupons", "Cupones"],
  ["/admin/globaldiscount", "Descuento global"],
  ["/admin/iva-envio", "IVA y envío"],
  ["/admin/extrataxes", "Impuestos extra"],
];

// Panel del administrador. Aquí se cargan los datos y cada parte está en components/admin
export default function AdminPage() {
  const { user, loadingAuth } = useContext(AuthContext);
  const { avisar } = useAviso();
  const [productos, setProductos] = useState([]);
  const [categorias, setCategorias] = useState([]);
  const [asignaciones, setAsignaciones] = useState([]); // Qué categorías tiene cada producto
  const [descuentoGlobal, setDescuentoGlobal] = useState(0);
  const [editando, setEditando] = useState(null);
  const [porBorrar, setPorBorrar] = useState(null); // { ruta, nombre } de lo que se va a borrar

  const esAdmin = user?.role === "Admin";

  // Trae los productos y las categorías
  const cargar = async () => {
    try {
      const [p, c, a, s] = await Promise.all([API.get("/products"), API.get("/categories"), API.get("/categories/allassignments"), API.get("/settings")]);
      setProductos(p.data);
      setCategorias(c.data);
      setAsignaciones(a.data);
      setDescuentoGlobal(Number(s.data.globalDiscountPercent) || 0);
    } catch (err) {
      avisar(mensajeDeError(err, "No se pudieron cargar los datos."), "error");
    }
  };

  useEffect(() => {
    if (esAdmin) cargar();
  }, [esAdmin]);

  const categoriasDe = (productId) => asignaciones.filter((a) => a.productId === productId).map((a) => a.categoryId);
  const nombresDeCategorias = (productId) =>
    categoriasDe(productId).map((id) => categorias.find((c) => c.id === id)?.name).filter(Boolean).join(", ") || "sin categoría";

  // Borra lo que se confirmó
  const confirmarBorrado = async () => {
    try {
      await API.delete(porBorrar.ruta);
      avisar(`Se borró "${porBorrar.nombre}".`);
      if (porBorrar.ruta === `/products/${editando?.id}`) setEditando(null);
      cargar();
    } catch (err) {
      avisar(mensajeDeError(err), "error");
    }
    setPorBorrar(null);
  };

  if (loadingAuth) return null;
  if (!esAdmin) return <p className="mt-4 text-center">No tienes permisos de Admin.</p>;

  return (
    <section className="mx-auto max-w-7xl rounded-xl border border-borde bg-white p-4 sm:p-6">
      <Breadcrumb items={[{ label: "Inicio", href: "/" }, { label: "Panel de administración" }]} />
      <Typography variant="h4" component="h1" fontWeight="bold" my={3} sx={{ fontSize: { xs: "1.5rem", sm: "2rem" } }}>
        Panel de administración
      </Typography>
      <nav aria-label="Secciones del panel" className="mb-4 flex flex-wrap gap-2">
        {secciones.map(([ruta, titulo]) => (
          <Button key={ruta} component={Link} href={ruta} variant="outlined">{titulo}</Button>
        ))}
      </nav>

      <FormularioProducto
        producto={editando}
        categorias={categorias}
        categoriasDelProducto={editando ? categoriasDe(editando.id) : []}
        descuentoGlobal={descuentoGlobal}
        onGuardado={(mensaje) => {
          avisar(mensaje);
          setEditando(null);
          cargar();
        }}
        onCancelar={() => setEditando(null)}
      />
      <ListaProductos
        productos={productos}
        nombresDeCategorias={nombresDeCategorias}
        descuentoGlobal={descuentoGlobal}
        onEditar={(p) => {
          setEditando(p);
          window.scrollTo({ top: 0, behavior: "smooth" });
        }}
        onBorrar={(p) => setPorBorrar({ ruta: `/products/${p.id}`, nombre: p.name })}
      />
      <ListaCategorias
        categorias={categorias}
        onCambio={cargar}
        onBorrar={(c) => setPorBorrar({ ruta: `/categories/${c.id}`, nombre: c.name })}
      />

      <Dialog open={Boolean(porBorrar)} onClose={() => setPorBorrar(null)}>
        <DialogTitle>Confirmar</DialogTitle>
        <DialogContent>¿Borrar "{porBorrar?.nombre}"? No se puede deshacer.</DialogContent>
        <DialogActions>
          <Button onClick={() => setPorBorrar(null)} color="inherit">Cancelar</Button>
          <Button onClick={confirmarBorrado} color="error" variant="contained">Borrar</Button>
        </DialogActions>
      </Dialog>
    </section>
  );
}
