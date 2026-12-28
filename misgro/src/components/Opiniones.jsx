"use client";

import { useContext, useEffect, useState } from "react";
import { AuthContext } from "../context/AuthContext";
import { useAviso } from "../context/AvisoContext";
import API, { urlImagen } from "../services/api";
import { mensajeDeError } from "../utils/errores";
import { olvidarResumen } from "../utils/opiniones";
import Estrellas from "./Estrellas";

// Opiniones de un producto y formulario para dejar una nueva
export default function Opiniones({ productId }) {
  const { user } = useContext(AuthContext);
  const { avisar } = useAviso();
  const [opiniones, setOpiniones] = useState([]);
  const [puedeOpinar, setPuedeOpinar] = useState(false);
  const [estrellas, setEstrellas] = useState(0);
  const [comentario, setComentario] = useState("");
  const [foto, setFoto] = useState(null);
  const [error, setError] = useState("");
  const [enviando, setEnviando] = useState(false);

  const esPersonal = user?.role === "Admin" || user?.role === "Supervisor";

  const cargar = async () => {
    try {
      const res = await API.get(`/reviews/product/${productId}`);
      setOpiniones(res.data.reviews);
      setPuedeOpinar(res.data.canReview);
    } catch {
      setOpiniones([]);
    }
  };

  // Se carga otra vez si la persona inicia o cierra sesión
  useEffect(() => {
    cargar();
  }, [productId, user]);

  const enviar = async (e) => {
    e.preventDefault();
    if (estrellas === 0) return setError("Elige cuántas estrellas le das.");
    setError("");
    setEnviando(true);
    const datos = new FormData();
    datos.append("rating", estrellas);
    datos.append("comment", comentario);
    if (foto) datos.append("image", foto);
    try {
      await API.post(`/reviews/product/${productId}`, datos);
      avisar("Gracias por tu opinión.");
      setEstrellas(0);
      setComentario("");
      setFoto(null);
      olvidarResumen();
      await cargar();
    } catch (err) {
      setError(mensajeDeError(err));
    }
    setEnviando(false);
  };

  const borrar = async (id) => {
    if (!window.confirm("¿Borrar esta opinión?")) return;
    try {
      await API.delete(`/reviews/${id}`);
      olvidarResumen();
      await cargar();
    } catch (err) {
      avisar(mensajeDeError(err), "error");
    }
  };

  const promedio = opiniones.length ? opiniones.reduce((suma, o) => suma + o.rating, 0) / opiniones.length : 0;

  return (
    <section className="mt-16" aria-labelledby="titulo-opiniones">
      <h2 id="titulo-opiniones" className="text-xl font-bold sm:text-2xl">Opiniones</h2>
      {opiniones.length > 0 ? (
        <p className="mt-2 flex items-center gap-2">
          <Estrellas valor={promedio} />
          <span>{promedio.toFixed(1)} de 5</span>
          <span className="text-suave">({opiniones.length})</span>
        </p>
      ) : (
        <p className="mt-2 text-suave">Todavía no hay opiniones de este producto.</p>
      )}

      {puedeOpinar && (
        <form onSubmit={enviar} className="mt-6 rounded-xl border border-borde bg-superficie p-5">
          <p className="font-semibold">Compraste este producto. ¿Qué te pareció?</p>
          <Estrellas valor={estrellas} onElegir={setEstrellas} tamano="medium" />
          <label htmlFor="comentario" className="mt-3 block text-sm font-medium">Tu comentario</label>
          <textarea
            id="comentario"
            required
            minLength={3}
            maxLength={1000}
            rows={3}
            value={comentario}
            onChange={(e) => setComentario(e.target.value)}
            className="mt-1 w-full rounded-lg border border-borde bg-fondo p-3"
          />
          <label htmlFor="foto" className="mt-3 block text-sm font-medium">Foto (opcional, hasta 2 MB)</label>
          <input
            id="foto"
            type="file"
            accept="image/jpeg,image/png,image/webp"
            onChange={(e) => setFoto(e.target.files?.[0] || null)}
            className="mt-1 block w-full text-sm"
          />
          {error && <p role="alert" className="mt-3 text-sm font-medium text-rojo">{error}</p>}
          <button type="submit" disabled={enviando} className="btn-primary mt-4">
            {enviando ? "Enviando..." : "Publicar opinión"}
          </button>
        </form>
      )}

      <ul className="mt-6 space-y-4">
        {opiniones.map((o) => (
          <li key={o.id} className="rounded-xl border border-borde bg-superficie p-5">
            <div className="flex flex-wrap items-center gap-x-3 gap-y-1">
              <Estrellas valor={o.rating} />
              <span className="font-semibold">{o.author}</span>
              <span className="text-sm text-suave">{new Date(o.createdAt).toLocaleDateString("es-EC")}</span>
              <span className="text-sm text-precio">Compra verificada</span>
              {(o.isMine || esPersonal) && (
                <button onClick={() => borrar(o.id)} className="ml-auto cursor-pointer text-sm text-rojo hover:underline">Borrar</button>
              )}
            </div>
            <p className="mt-2 whitespace-pre-line break-words">{o.comment}</p>
            {o.imageUrl && (
              <img src={urlImagen(o.imageUrl)} alt={`Foto de ${o.author}`} loading="lazy" className="mt-3 max-h-60 rounded-lg" />
            )}
          </li>
        ))}
      </ul>
    </section>
  );
}
