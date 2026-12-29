"use client";

import { useContext, useEffect, useState } from "react";
import { AuthContext } from "../../../context/AuthContext";
import API from "../../../services/api";
import {
  Card,
  CardContent,
  Typography,
  TextField,
  Button,
  Snackbar,
  Alert,
  Dialog,
  DialogTitle,
  DialogContent,
  DialogActions,
  Checkbox,
  FormControlLabel,
  Box,
} from "@mui/material";
import Breadcrumb from "../../../components/Breadcrumb";
import { useRouter } from "next/navigation";

// Descuento para todos los productos de la tienda
export default function GlobalDiscountPage() {
  const { user, loadingAuth } = useContext(AuthContext);
  const router = useRouter();

  // Porcentaje de descuento
  const [globalDiscount, setGlobalDiscount] = useState(0);
  // Si el descuento está encendido
  const [globalActive, setGlobalActive] = useState(false);
  // Si se está editando
  const [editing, setEditing] = useState(false);
  const [saving, setSaving] = useState(false);

  // Ventana para confirmar
  const [confirmOpen, setConfirmOpen] = useState(false);

  // Mensajes
  const [snackOpen, setSnackOpen] = useState(false);
  const [snackMsg, setSnackMsg] = useState("");
  const [snackType, setSnackType] = useState("success");
  const openSnack = (msg, type = "success") => {
    setSnackMsg(msg);
    setSnackType(type);
    setSnackOpen(true);
  };
  const closeSnack = () => setSnackOpen(false);

  // Trae el descuento actual
  useEffect(() => {
    if (!loadingAuth && user && user.role === "Admin") {
      loadSetting();
    }
  }, [loadingAuth, user]);

  const loadSetting = async () => {
    try {
      const res = await API.get("/settings");
      const discount = Number(res.data.globalDiscountPercent) || 0;
      setGlobalDiscount(discount);
      setGlobalActive(discount > 0);
      setEditing(false);
    } catch (error) {
      openSnack("Error al cargar configuración", "error");
    }
  };

  const handleCheckboxChange = (e) => {
    setGlobalActive(e.target.checked);
  };

  const handleDiscountChange = (e) => {
    let value = e.target.value;
    // Solo números, hasta 100
    value = value.replace(/\D/g, "");
    if (value.length > 3) {
      value = value.slice(0, 3);
    }
    let num = parseInt(value || "0", 10);
    if (num > 100) num = 100;
    setGlobalDiscount(num.toString());
  };

  const handleModify = () => {
    setEditing(true);
  };

  // Antes de guardar pide confirmar
  const handleSave = () => {
    setConfirmOpen(true);
  };

  // Quita el descuento de cada producto
  const resetIndividualDiscounts = async () => {
    try {
      const res = await API.get("/products");
      const allProducts = res.data || [];
      for (const p of allProducts) {
        await API.put(`/products/${p.id}`, {
          ...p,
          discountPercent: 0,
          isDiscountActive: false,
        });
      }
    } catch (err) {
      console.error("Error reseteando descuentos individuales:", err);
    }
  };

  // Guarda el cambio
  const handleConfirmUpdate = async () => {
    setConfirmOpen(false);
    setSaving(true);

    try {
      // Primero quita los descuentos de cada producto
      await resetIndividualDiscounts();

      // Después guarda el descuento de la tienda. Si está apagado, queda en 0
      const finalDiscount = globalActive ? parseInt(globalDiscount, 10) : 0;
      const current = await API.get("/settings");
      const finalPayload = {
        taxRate: current.data.taxRate,
        shippingCost: current.data.shippingCost,
        globalDiscountPercent: finalDiscount,
      };
      await API.put("/settings", finalPayload);

      openSnack(
        "Descuento global actualizado y descuento individual reseteado.",
        "success"
      );

      setEditing(false);
    } catch (err) {
      openSnack("Error al actualizar descuento global", "error");
    }
    setSaving(false);
  };

  const handleCancelUpdate = () => {
    setConfirmOpen(false);
  };

  const handleBack = () => {
    // Al volver no se guarda nada
    loadSetting();
    router.push("/admin");
  };

  if (loadingAuth) {
    return <p className="mt-4">Cargando autenticación...</p>;
  }
  if (!user || user.role !== "Admin") {
    return <p className="mt-4 text-center">No tienes permisos de Admin</p>;
  }

  return (
    <div className="max-w-md mx-auto bg-white p-4 mt-4 rounded shadow">
      <Breadcrumb
        items={[
          { label: "Inicio", href: "/" },
          { label: "Admin", href: "/admin" },
          { label: "Descuento Global", href: "/admin/globaldiscount" },
        ]}
      />
      <div className="mb-4">
        <Button variant="outlined" color="primary" onClick={handleBack}>
          Volver
        </Button>
      </div>
      <Typography variant="h5" fontWeight="bold" mb={4} textAlign="center">
        Descuento Global
      </Typography>
      <Card>
        <CardContent>
          <Typography variant="body1" fontWeight="bold" mb={2}>
            Ajustar Descuento Global (%)
          </Typography>
          <Box display="flex" flexDirection="column" gap={2}>
            <FormControlLabel
              control={
                <Checkbox
                  checked={globalActive}
                  onChange={handleCheckboxChange}
                  disabled={!editing}
                />
              }
              label="Activar descuento global"
            />
            <TextField
              type="number"
              inputProps={{
                min: 0,
                max: 100,
                style: { textAlign: "center" },
              }}
              label="Descuento (%)"
              value={globalDiscount}
              onChange={handleDiscountChange}
              sx={{ width: "120px" }}
              disabled={!globalActive || !editing}
            />
            <div className="mt-3 flex gap-3">
              <Button
                onClick={handleSave}
                disabled={saving || !editing}
                variant="contained"
                color="success"
              >
                {saving ? "Guardando..." : "Guardar"}
              </Button>
              <Button
                onClick={handleModify}
                variant="contained"
                color="primary"
                disabled={editing}
              >
                Modificar descuento global
              </Button>
            </div>
          </Box>
        </CardContent>
      </Card>

      {/* Ventana para confirmar */}
      <Dialog open={confirmOpen} onClose={handleCancelUpdate}>
        <DialogTitle>Confirmar actualización</DialogTitle>
        <DialogContent>
          <Typography>
            ¿Estás seguro de actualizar el descuento global? Al hacerlo, se
            reseteará el descuento individual (se borrará) de cada producto.
          </Typography>
        </DialogContent>
        <DialogActions>
          <Button onClick={handleCancelUpdate} color="inherit">
            Cancelar
          </Button>
          <Button onClick={handleConfirmUpdate} color="error" variant="contained">
            Aceptar
          </Button>
        </DialogActions>
      </Dialog>

      <Snackbar
        open={snackOpen}
        autoHideDuration={3000}
        onClose={closeSnack}
        anchorOrigin={{ vertical: "top", horizontal: "right" }}
      >
        <Alert onClose={closeSnack} severity={snackType} sx={{ width: "100%" }}>
          {snackMsg}
        </Alert>
      </Snackbar>
    </div>
  );
}
