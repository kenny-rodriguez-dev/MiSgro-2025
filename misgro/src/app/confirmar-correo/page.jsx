"use client";

import { Suspense, useState } from "react";
import { useRouter, useSearchParams } from "next/navigation";
import API from "../../services/api";
import { useAviso } from "../../context/AvisoContext";
import { mensajeDeError } from "../../utils/errores";

// Pide el código que llegó al correo
function Formulario() {
  const router = useRouter();
  const correo = useSearchParams().get("email") || "";
  const { avisar } = useAviso();
  const [codigo, setCodigo] = useState("");
  const [error, setError] = useState("");
  const [enviando, setEnviando] = useState(false);

  // Envía el código
  const confirmar = async (e) => {
    e.preventDefault();
    setError("");
    setEnviando(true);
    try {
      await API.post("/auth/confirmemail", { email: correo, code: codigo });
      avisar("Correo confirmado. Ya puedes iniciar sesión.");
      router.push("/login");
    } catch (err) {
      setError(mensajeDeError(err));
      setEnviando(false);
    }
  };

  // Pide otro código
  const pedirOtro = async () => {
    setError("");
    try {
      const res = await API.post("/auth/resendconfirmation", { email: correo });
      avisar(res.data, "info");
    } catch (err) {
      setError(mensajeDeError(err));
    }
  };

  return (
    <div className="mx-auto mt-8 max-w-md rounded-2xl border border-borde bg-superficie p-6 sm:p-8">
      <h1 className="text-2xl font-bold">Confirma tu correo</h1>
      <p className="mt-2 text-suave">
        Enviamos un código de 6 números a <strong className="break-all text-texto">{correo}</strong>. Si no lo ves, revisa la carpeta de spam.
      </p>
      <form onSubmit={confirmar} className="mt-6">
        <label htmlFor="codigo" className="block text-sm font-medium">Código</label>
        <input
          id="codigo"
          required
          inputMode="numeric"
          autoComplete="one-time-code"
          pattern="[0-9]{6}"
          maxLength={6}
          value={codigo}
          onChange={(e) => setCodigo(e.target.value.replace(/\D/g, ""))}
          className="mt-1 w-full rounded-lg border border-borde bg-fondo p-3 text-center text-2xl tracking-[0.5em]"
        />
        {error && <p role="alert" className="mt-3 text-sm font-medium text-rojo">{error}</p>}
        <button type="submit" disabled={enviando || codigo.length !== 6} className="btn-primary mt-5 w-full">Confirmar</button>
      </form>
      <button onClick={pedirOtro} className="mt-4 w-full cursor-pointer text-sm underline">Enviar otro código</button>
    </div>
  );
}

// useSearchParams necesita estar dentro de Suspense para poder compilar la página
export default function ConfirmarCorreoPage() {
  return (
    <Suspense>
      <Formulario />
    </Suspense>
  );
}
