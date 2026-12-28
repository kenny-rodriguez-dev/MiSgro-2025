// Calcula el precio que se muestra. El descuento global de la tienda va antes que el del producto: no se suman.
// Usa el mismo redondeo que la API, para que el carrito y el pedido coincidan
export function calcularPrecio(product, descuentoGlobal = 0) {
  const porcentaje =
    descuentoGlobal > 0
      ? descuentoGlobal
      : product.isDiscountActive
        ? product.discountPercent
        : 0;

  // La suma mínima corrige la imprecisión de JavaScript con decimales (42.415 debe subir a 42.42)
  const centavos = Math.round(product.price * (100 - porcentaje) + 0.000001);
  return { porcentaje, final: Math.max(0, centavos / 100) };
}

// Escribe un monto como dinero, por ejemplo $12.50
export const dinero = (monto) => `$${Number(monto || 0).toFixed(2)}`;
