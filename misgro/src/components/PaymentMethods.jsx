"use client";

import { Typography } from "@mui/material";

// Aviso de los métodos de pago
export default function PaymentMethods() {
  return (
    <div className="my-6 text-center">
      <Typography variant="h5" sx={{ fontWeight: "bold", mb: 1 }}>
        Métodos de Pago
      </Typography>
      <Typography variant="body2" color="text.secondary">
        Tarjeta de Crédito, PayPal, Transferencia Bancaria, etc.
      </Typography>
    </div>
  );
}
