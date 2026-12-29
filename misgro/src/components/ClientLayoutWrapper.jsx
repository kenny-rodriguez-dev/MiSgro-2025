"use client";
import { useState, useEffect, useContext } from 'react';
import NavBar from './NavBar';
import Footer from './Footer';
import { AuthContext } from '../context/AuthContext';

// Ventana de sesión vencida
import { Dialog, DialogTitle, DialogContent, DialogActions, Button, Typography, Backdrop } from '@mui/material';

// Pone el menú, la página y el pie. También muestra el aviso cuando la sesión vence
export default function ClientLayoutWrapper({ children }) {
  const [isMounted, setIsMounted] = useState(false);
  // Dice si hay que mostrar el aviso de sesión vencida
  const { sessionExpiredModalOpen, handleModalCloseAndRedirect } = useContext(AuthContext);

  useEffect(() => {
    setIsMounted(true);
  }, []);

  if (!isMounted) {
    return null;
  }

  return (
    <>
      <NavBar />
      <main className="flex-grow max-w-7xl mx-auto w-full px-4 py-6">
        {children}
      </main>
      <Footer />

      {/* Aviso de sesión vencida */}
      <Dialog
        open={sessionExpiredModalOpen}
        aria-labelledby="session-expired-dialog-title"
        aria-describedby="session-expired-dialog-description"
        slots={{ backdrop: Backdrop }}
        slotProps={{
          backdrop: {
            sx: {
              backgroundColor: 'rgba(0, 0, 0, 0.7)',
              backdropFilter: 'blur(3px)',
            },
          },
        }}
        PaperProps={{
            sx: {
                borderRadius: '12px',
                p: 2,
            }
        }}
      >
        <DialogTitle id="session-expired-dialog-title" sx={{ textAlign: 'center', fontWeight: 'bold' }}>
          Sesión Expirada
        </DialogTitle>
        <DialogContent>
          <Typography id="session-expired-dialog-description" sx={{ textAlign: 'center' }}>
            Tu sesión ha finalizado. Por favor, vuelve a iniciar sesión para continuar.
          </Typography>
        </DialogContent>
        <DialogActions sx={{ justifyContent: 'center', p: '0 16px 16px' }}>
          <Button onClick={handleModalCloseAndRedirect} variant="contained" color="error" autoFocus>
            Volver a Iniciar Sesión
          </Button>
        </DialogActions>
      </Dialog>
    </>
  );
}
