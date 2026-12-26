// Calcula el precio que se muestra. El descuento global de la tienda va antes que el del producto
export function calcularPrecio(product, descuentoGlobal = 0) {
  const porcentaje =
    descuentoGlobal > 0
      ? descuentoGlobal
      : product.isDiscountActive
        ? product.discountPercent
        : 0;

  return {
    porcentaje,
    final: Math.max(0, product.price * (1 - porcentaje / 100)),
  };
}
