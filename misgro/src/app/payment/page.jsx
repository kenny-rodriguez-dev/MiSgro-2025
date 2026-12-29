"use client";

import { useContext, useEffect, useRef, useState } from "react";
import { useRouter } from "next/navigation";
import API from "../../services/api";
import { AuthContext } from "../../context/AuthContext";
import { CartContext } from "../../context/CartContext";
import Breadcrumb from "../../components/Breadcrumb";
import { mensajeDeError } from "../../utils/errores";
import { dinero } from "../../utils/precio";

const campo = "mt-1 w-full rounded-lg border border-borde bg-fondo p-2.5";
const tarjetaVacia = { numero: "", titular: "", mes: "", anio: "", cvv: "" };

// Los datos de entrega se escribieron en el carrito y se guardaron en el navegador
const leer = (clave) => JSON.parse(localStorage.getItem(clave) || "null");

// Carga una sola vez el botón oficial de PayPal
let cargaDePaypal = null;
// Agrega el botón de PayPal a la página
function cargarPaypal(clientId) {
  cargaDePaypal ??= new Promise((listo, fallo) => {
    const script = document.createElement("script");
    script.src = `https://www.paypal.com/sdk/js?client-id=${encodeURIComponent(clientId)}&currency=USD&locale=es_EC`;
    script.onload = () => listo(window.paypal);
    script.onerror = () => {
      cargaDePaypal = null;
      fallo(new Error("No se pudo cargar PayPal."));
    };
    document.head.appendChild(script);
  });
  return cargaDePaypal;
}

// Pago del pedido
export default function PaymentPage() {
  const router = useRouter();
  const { user, loadingAuth } = useContext(AuthContext);
  const { fetchCartFromDB } = useContext(CartContext);

  const [guardados, setGuardados] = useState([]);
  const [paypalId, setPaypalId] = useState(null);
  const [cuentas, setCuentas] = useState(null);
  const [cupon, setCupon] = useState("");
  const [metodo, setMetodo] = useState("Tarjeta"); // "Tarjeta", "PayPal" o el número de un método guardado
  const [tarjeta, setTarjeta] = useState(tarjetaVacia);
  const [error, setError] = useState("");
  const [pagando, setPagando] = useState(false);
  const botonPaypal = useRef(null);

  useEffect(() => {
    if (loadingAuth) return;
    if (!user) return router.replace("/login");
    const codigo = localStorage.getItem("temp_coupon") || "";
    setCupon(codigo);
    API.get("/orders/quote", { params: codigo ? { coupon: codigo } : {} })
      .then((res) => setCuentas(res.data))
      .catch((err) => setError(mensajeDeError(err)));
    API.get(`/myaccount/paymentmethods?userId=${user.id}`).then((res) => setGuardados(res.data)).catch(() => {});
    API.get("/payments/config").then((res) => setPaypalId(res.data.paypalClientId)).catch(() => {});
  }, [loadingAuth, user, router]);

  // Termina la compra. Con PayPal, la API cobra la orden antes de guardar el pedido
  const comprar = async (paymentMethod, payPalOrderId = null) => {
    setError("");
    setPagando(true);
    try {
      const res = await API.post("/orders/checkout", {
        paymentMethod,
        payPalOrderId,
        userId: user.id,
        couponCode: cupon || null,
        shipping: leer("temp_shipping"),
        billing: leer("temp_billing"),
        client: leer("temp_client"),
      });
      localStorage.removeItem("temp_coupon");
      await fetchCartFromDB(user.id);
      router.push(`/payment/success?orderId=${res.data.orderId}`);
    } catch (err) {
      setError(mensajeDeError(err, "No se pudo procesar la compra."));
      setPagando(false);
    }
  };

  // Dibuja el botón de PayPal cuando se elige ese método
  useEffect(() => {
    if (metodo !== "PayPal" || !paypalId || !cuentas) return;
    let boton;
    let activo = true;
    cargarPaypal(paypalId)
      .then((paypal) => {
        if (!activo || !botonPaypal.current) return;
        boton = paypal.Buttons({
          createOrder: async () => {
            const res = await API.post("/payments/paypal", null, { params: cupon ? { coupon: cupon } : {} });
            return res.data.id;
          },
          onApprove: (datos) => comprar("PayPal", datos.orderID),
          onError: (err) => setError(mensajeDeError(err, "PayPal no pudo procesar el pago.")),
        });
        return boton.render(botonPaypal.current);
      })
      .catch((err) => activo && setError(err.message));
    return () => {
      activo = false;
      boton?.close();
    };
  }, [metodo, paypalId, cuentas, cupon]);

  // Paga con la tarjeta escrita o con un método guardado
  const pagar = (e) => {
    e.preventDefault();
    if (typeof metodo === "number") {
      const elegido = guardados.find((g) => g.id === metodo);
      return comprar(`${elegido.type} ${elegido.maskedData}`.slice(0, 50));
    }
    // De la tarjeta escrita no se envía nada a la API: el pago es simulado
    comprar(metodo);
  };

  if (loadingAuth || !user) return null;

  const opcion = (valor, titulo, detalle) => (
    <label key={valor} className={`flex cursor-pointer items-center gap-3 rounded-lg border p-4 ${metodo === valor ? "border-verde" : "border-borde"}`}>
      <input type="radio" name="metodo" checked={metodo === valor} onChange={() => setMetodo(valor)} />
      <span>
        <span className="font-medium">{titulo}</span>
        {detalle && <span className="block text-sm text-suave">{detalle}</span>}
      </span>
    </label>
  );
  const cambiar = (nombre) => (e) => setTarjeta({ ...tarjeta, [nombre]: e.target.value });
  const conBotonDePaypal = metodo === "PayPal" && paypalId;

  return (
    <div className="mx-auto max-w-4xl">
      <Breadcrumb items={[{ label: "Inicio", href: "/" }, { label: "Carrito", href: "/cart" }, { label: "Pago" }]} />
      <h1 className="mt-6 text-2xl font-bold">Elige cómo pagar</h1>
      <p className="mt-2 text-suave">Esta es una demostración: no se cobra dinero real. No escribas los datos de una tarjeta verdadera.</p>

      <form onSubmit={pagar} className="mt-6 grid items-start gap-6 md:grid-cols-[1fr_18rem]">
        <div className="space-y-3">
          {guardados.map((g) => opcion(g.id, g.type, g.maskedData))}
          {opcion("Tarjeta", "Tarjeta nueva", "Pago simulado")}
          {opcion("PayPal", "PayPal", paypalId ? "Modo de prueba de PayPal" : "Pago simulado")}

          {metodo === "Tarjeta" && (
            <div className="grid grid-cols-3 gap-4 rounded-xl border border-borde bg-superficie p-5">
              <label className="col-span-3 text-sm font-medium">Número de tarjeta
                <input required inputMode="numeric" minLength={13} maxLength={19} placeholder="4242 4242 4242 4242" value={tarjeta.numero} onChange={cambiar("numero")} className={campo} />
              </label>
              <label className="col-span-3 text-sm font-medium">Titular
                <input required maxLength={60} value={tarjeta.titular} onChange={cambiar("titular")} className={campo} />
              </label>
              <label className="text-sm font-medium">Mes
                <input required pattern="0[1-9]|1[0-2]" title="Dos números, de 01 a 12" maxLength={2} placeholder="09" value={tarjeta.mes} onChange={cambiar("mes")} className={campo} />
              </label>
              <label className="text-sm font-medium">Año
                <input required pattern="[0-9]{2}" title="Dos números" maxLength={2} placeholder="29" value={tarjeta.anio} onChange={cambiar("anio")} className={campo} />
              </label>
              <label className="text-sm font-medium">CVV
                <input required pattern="[0-9]{3,4}" title="Tres o cuatro números" maxLength={4} placeholder="123" value={tarjeta.cvv} onChange={cambiar("cvv")} className={campo} />
              </label>
            </div>
          )}
        </div>

        <aside className="rounded-xl border border-borde bg-superficie p-5">
          <h2 className="font-semibold">Total a pagar</h2>
          {cuentas && (
            <>
              {cuentas.descuento > 0 && <p className="mt-1 text-sm text-suave">Incluye el cupón {cuentas.cupon}: -{dinero(cuentas.descuento)}</p>}
              <p className="mt-2 text-3xl font-bold text-precio">{dinero(cuentas.total)}</p>
            </>
          )}
          {error && <p role="alert" className="mt-3 text-sm font-medium text-rojo">{error}</p>}
          <div className="mt-5 space-y-3">
            {conBotonDePaypal ? (
              <div ref={botonPaypal} />
            ) : (
              <button type="submit" disabled={pagando || !cuentas} className="btn-primary w-full">{pagando ? "Procesando..." : "Pagar"}</button>
            )}
            <button type="button" onClick={() => router.push("/cart")} className="btn-secondary w-full">Volver al carrito</button>
          </div>
        </aside>
      </form>
    </div>
  );
}
