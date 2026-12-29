"use client";

import { useContext, useEffect, useState } from "react";
import API from "../../../services/api";
import { AuthContext } from "../../../context/AuthContext";
import { useAviso } from "../../../context/AvisoContext";
import Breadcrumb from "../../../components/Breadcrumb";
import { mensajeDeError } from "../../../utils/errores";
import { dinero } from "../../../utils/precio";

const vacio = { code: "", discountPercent: 10, minSubtotal: 0, maxUses: "", expiresAt: "", isActive: true };
const campo = "mt-1 w-full rounded-lg border border-borde bg-fondo p-2.5";

// Crear, editar, apagar y borrar cupones
export default function CouponsPage() {
  const { user, loadingAuth } = useContext(AuthContext);
  const { avisar } = useAviso();
  const [cupones, setCupones] = useState([]);
  const [form, setForm] = useState(vacio);
  const [editando, setEditando] = useState(null); // Número del cupón que se está editando
  const [error, setError] = useState("");

  const esAdmin = user?.role === "Admin";

  const cargar = () => API.get("/coupons").then((res) => setCupones(res.data)).catch((err) => avisar(mensajeDeError(err), "error"));

  useEffect(() => {
    if (esAdmin) cargar();
  }, [esAdmin]);

  // Los campos vacíos se envían como null: sin límite de usos o sin fecha
  const paraEnviar = (c) => ({
    code: c.code,
    discountPercent: Number(c.discountPercent),
    minSubtotal: Number(c.minSubtotal),
    maxUses: c.maxUses ? Number(c.maxUses) : null,
    expiresAt: c.expiresAt || null,
    isActive: c.isActive,
  });

  const limpiar = () => {
    setForm(vacio);
    setEditando(null);
    setError("");
  };

  // Crea el cupón, o lo edita si ya existía
  const guardar = async (e) => {
    e.preventDefault();
    setError("");
    // El cupón vale hasta el final del día elegido, en hora de Ecuador
    const datos = paraEnviar({ ...form, expiresAt: form.expiresAt && `${form.expiresAt}T23:59:59-05:00` });
    try {
      if (editando) await API.put(`/coupons/${editando}`, datos);
      else await API.post("/coupons", datos);
      avisar(editando ? "Cupón actualizado." : "Cupón creado.");
      limpiar();
      cargar();
    } catch (err) {
      setError(mensajeDeError(err));
    }
  };

  const editar = (c) => {
    setEditando(c.id);
    setError("");
    setForm({ ...c, maxUses: c.maxUses ?? "", expiresAt: c.expiresAt ? new Date(`${c.expiresAt}Z`).toLocaleDateString("en-CA", { timeZone: "America/Guayaquil" }) : "" });
    window.scrollTo({ top: 0, behavior: "smooth" });
  };

  // Apaga o enciende un cupón
  const cambiarEstado = async (c) => {
    try {
      await API.put(`/coupons/${c.id}`, paraEnviar({ ...c, expiresAt: c.expiresAt && `${c.expiresAt}Z`, isActive: !c.isActive }));
      cargar();
    } catch (err) {
      avisar(mensajeDeError(err), "error");
    }
  };

  const borrar = async (c) => {
    if (!window.confirm(`¿Borrar el cupón ${c.code}?`)) return;
    try {
      await API.delete(`/coupons/${c.id}`);
      if (editando === c.id) limpiar();
      cargar();
    } catch (err) {
      avisar(mensajeDeError(err), "error");
    }
  };

  if (loadingAuth) return null;
  if (!esAdmin) return <p className="mt-4 text-center">No tienes permisos.</p>;

  const cambiar = (nombre) => (e) => setForm({ ...form, [nombre]: e.target.type === "checkbox" ? e.target.checked : e.target.value });

  return (
    <div className="mx-auto max-w-5xl">
      <Breadcrumb items={[{ label: "Inicio", href: "/" }, { label: "Panel de administración", href: "/admin" }, { label: "Cupones" }]} />
      <h1 className="mt-6 text-2xl font-bold">Cupones</h1>

      <form onSubmit={guardar} className="mt-4 rounded-xl border border-borde bg-superficie p-6">
        <h2 className="font-semibold">{editando ? "Editar cupón" : "Nuevo cupón"}</h2>
        <div className="mt-4 grid gap-4 sm:grid-cols-2 lg:grid-cols-5">
          <label className="text-sm font-medium">Código
            <input required minLength={3} maxLength={30} pattern="[A-Za-z0-9\-]+" title="Solo letras, números y guiones" value={form.code} onChange={cambiar("code")} className={`${campo} uppercase`} />
          </label>
          <label className="text-sm font-medium">Descuento (%)
            <input required type="number" min={1} max={90} value={form.discountPercent} onChange={cambiar("discountPercent")} className={campo} />
          </label>
          <label className="text-sm font-medium">Compra mínima ($)
            <input required type="number" min={0} step="0.01" value={form.minSubtotal} onChange={cambiar("minSubtotal")} className={campo} />
          </label>
          <label className="text-sm font-medium">Usos máximos
            <input type="number" min={1} placeholder="Sin límite" value={form.maxUses} onChange={cambiar("maxUses")} className={campo} />
          </label>
          <label className="text-sm font-medium">Vence el
            <input type="date" value={form.expiresAt} onChange={cambiar("expiresAt")} className={campo} />
          </label>
        </div>
        <label className="mt-4 flex items-center gap-2 text-sm">
          <input type="checkbox" checked={form.isActive} onChange={cambiar("isActive")} /> Activo
        </label>
        {error && <p role="alert" className="mt-3 text-sm font-medium text-rojo">{error}</p>}
        <div className="mt-5 flex gap-3">
          <button type="submit" className="btn-primary">{editando ? "Guardar" : "Crear cupón"}</button>
          {editando && <button type="button" onClick={limpiar} className="btn-secondary">Cancelar</button>}
        </div>
      </form>

      <ul className="mt-6 space-y-3">
        {cupones.map((c) => (
          <li key={c.id} className="flex flex-col gap-3 rounded-xl border border-borde bg-superficie p-4 sm:flex-row sm:items-center sm:gap-6">
            <div className="min-w-0 flex-1">
              <p className="font-semibold break-words">{c.code} <span className={c.isActive ? "text-precio" : "text-suave"}>{c.isActive ? "activo" : "apagado"}</span></p>
              <p className="text-sm text-suave">
                {c.discountPercent}% de descuento, desde {dinero(c.minSubtotal)}. Usado {c.usedCount}{c.maxUses ? ` de ${c.maxUses}` : ""} {c.usedCount === 1 && !c.maxUses ? "vez" : "veces"}.
                {c.expiresAt && ` Vence el ${new Date(`${c.expiresAt}Z`).toLocaleDateString("es-EC", { timeZone: "America/Guayaquil" })}.`}
              </p>
            </div>
            <div className="flex gap-4 text-sm font-medium">
              <button onClick={() => cambiarEstado(c)} className="cursor-pointer hover:underline">{c.isActive ? "Apagar" : "Activar"}</button>
              <button onClick={() => editar(c)} className="cursor-pointer hover:underline">Editar</button>
              <button onClick={() => borrar(c)} className="cursor-pointer text-rojo hover:underline">Borrar</button>
            </div>
          </li>
        ))}
      </ul>
    </div>
  );
}
