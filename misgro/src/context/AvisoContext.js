"use client";
import { createContext, useContext, useState } from "react";
import { useRouter } from "next/navigation";
import { Alert, Button, Snackbar } from "@mui/material";

const AvisoContext = createContext();

// Muestra avisos cortos en una esquina, sin detener la página como lo hacía alert()
export function AvisoProvider({ children }) {
  const router = useRouter();
  const [aviso, setAviso] = useState({ abierto: false, texto: "", tipo: "success", pideSesion: false });

  const cerrar = () => setAviso((anterior) => ({ ...anterior, abierto: false }));
  const avisar = (texto, tipo = "success") => setAviso({ abierto: true, texto, tipo, pideSesion: false });
  // Aviso con un botón que lleva a iniciar sesión
  const pedirSesion = (texto) => setAviso({ abierto: true, texto, tipo: "info", pideSesion: true });

  return (
    <AvisoContext.Provider value={{ avisar, pedirSesion }}>
      {children}
      <Snackbar
        open={aviso.abierto}
        autoHideDuration={4000}
        onClose={cerrar}
        anchorOrigin={{ vertical: "bottom", horizontal: "center" }}
      >
        <Alert
          onClose={aviso.pideSesion ? undefined : cerrar}
          severity={aviso.tipo}
          variant="filled"
          sx={{ alignItems: "center" }}
          action={
            aviso.pideSesion && (
              <Button color="inherit" size="small" onClick={() => { cerrar(); router.push("/login"); }}>
                Iniciar sesión
              </Button>
            )
          }
        >
          {aviso.texto}
        </Alert>
      </Snackbar>
    </AvisoContext.Provider>
  );
}

export const useAviso = () => useContext(AvisoContext);
