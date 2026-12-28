"use client";

import { useContext, useEffect, useState } from "react";
import { useRouter } from "next/navigation";
import API from "../../../services/api";
import { AuthContext } from "../../../context/AuthContext";
import { useAviso } from "../../../context/AvisoContext";
import Breadcrumb from "../../../components/Breadcrumb";
import { mensajeDeError } from "../../../utils/errores";

const campo = "mt-1 w-full rounded-lg border border-borde bg-fondo p-3";

// Datos personales: aquí se editan y también se puede eliminar la cuenta
export default function ProfilePage() {
  const { user, setUser, logout, loadingAuth } = useContext(AuthContext);
  const { avisar } = useAviso();
  const router = useRouter();
  const [perfil, setPerfil] = useState(null);
  const [error, setError] = useState("");
  const [guardando, setGuardando] = useState(false);
  const [confirmando, setConfirmando] = useState(false);
  const [correoEscrito, setCorreoEscrito] = useState("");
  const [errorEliminar, setErrorEliminar] = useState("");

  useEffect(() => {
    if (loadingAuth) return;
    if (!user) return router.push("/login");
    API.get("/myaccount/profile")
      .then((res) => setPerfil(res.data))
      .catch((err) => setError(mensajeDeError(err)));
    // Solo depende del número de usuario: al guardar cambia el nombre y no hace falta pedir todo otra vez
  }, [loadingAuth, user?.id]);

  const guardar = async (e) => {
    e.preventDefault();
    setError("");
    setGuardando(true);
    try {
      await API.put("/myaccount/profile", { firstName: perfil.firstName, lastName: perfil.lastName });
      // Actualiza también el nombre que se ve en el menú
      const nuevo = { ...user, firstName: perfil.firstName.trim(), lastName: perfil.lastName.trim() };
      localStorage.setItem("userData", JSON.stringify(nuevo));
      setUser(nuevo);
      avisar("Datos actualizados.");
    } catch (err) {
      setError(mensajeDeError(err));
    }
    setGuardando(false);
  };

  const eliminar = async (e) => {
    e.preventDefault();
    setErrorEliminar("");
    try {
      await API.delete("/myaccount", { data: { confirmEmail: correoEscrito } });
      avisar("Tu cuenta fue eliminada.");
      logout(); // Al cerrar la sesión, la página lleva sola a Iniciar Sesión
    } catch (err) {
      setErrorEliminar(mensajeDeError(err));
    }
  };

  if (!user) return null;

  return (
    <div className="mx-auto max-w-2xl">
      <Breadcrumb items={[{ label: "Inicio", href: "/" }, { label: "Mis Datos" }]} />
      <h1 className="mt-6 text-2xl font-bold">Mis datos</h1>
      {error && <p role="alert" className="mt-3 font-medium text-rojo">{error}</p>}

      {perfil && (
        <>
          <form onSubmit={guardar} className="mt-4 rounded-xl border border-borde bg-superficie p-6">
            <div className="grid gap-4 sm:grid-cols-2">
              <div>
                <label htmlFor="nombre" className="text-sm font-medium">Nombre</label>
                <input id="nombre" required maxLength={50} value={perfil.firstName} onChange={(e) => setPerfil({ ...perfil, firstName: e.target.value })} className={campo} />
              </div>
              <div>
                <label htmlFor="apellido" className="text-sm font-medium">Apellido</label>
                <input id="apellido" required maxLength={50} value={perfil.lastName} onChange={(e) => setPerfil({ ...perfil, lastName: e.target.value })} className={campo} />
              </div>
            </div>
            <p className="mt-4 text-sm text-suave">Correo: <span className="text-texto">{perfil.email}</span></p>
            <button type="submit" disabled={guardando} className="btn-primary mt-5">{guardando ? "Guardando..." : "Guardar cambios"}</button>
          </form>

          <section className="mt-8 rounded-xl border border-borde bg-superficie p-6">
            <h2 className="text-lg font-semibold">Eliminar mi cuenta</h2>
            <p className="mt-2 text-sm text-suave">
              Se borran tus datos, direcciones, métodos de pago, favoritos y opiniones. Tus pedidos se conservan sin ningún dato tuyo. No se puede deshacer.
            </p>
            {!confirmando ? (
              <button onClick={() => setConfirmando(true)} className="btn-secondary mt-4 border-rojo! text-rojo!">Eliminar mi cuenta</button>
            ) : (
              <form onSubmit={eliminar} className="mt-4">
                <label htmlFor="confirmar" className="text-sm font-medium">Para confirmar, escribe tu correo</label>
                <input id="confirmar" type="email" required value={correoEscrito} onChange={(e) => setCorreoEscrito(e.target.value)} className={campo} />
                {errorEliminar && <p role="alert" className="mt-3 text-sm font-medium text-rojo">{errorEliminar}</p>}
                <div className="mt-4 flex flex-wrap gap-3">
                  <button type="submit" className="cursor-pointer rounded-lg bg-[#d3161d] px-6 py-2.5 font-semibold text-white">Eliminar para siempre</button>
                  <button type="button" onClick={() => setConfirmando(false)} className="btn-secondary">Cancelar</button>
                </div>
              </form>
            )}
          </section>
        </>
      )}
    </div>
  );
}
