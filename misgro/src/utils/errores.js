// Saca el mensaje que envía la API. Si no hay uno claro, usa el texto por defecto
export function mensajeDeError(error, porDefecto = "Ocurrió un error. Intenta de nuevo.") {
  const datos = error?.response?.data;
  if (typeof datos === "string" && datos.trim()) return datos;
  return datos?.message || porDefecto;
}
