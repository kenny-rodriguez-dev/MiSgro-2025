"use client";

import { createContext, useState, useEffect, useContext } from "react";
import { createTheme, ThemeProvider as MuiThemeProvider } from "@mui/material/styles";

const ThemeContext = createContext();

// Colores y letra de la tienda para los componentes de Material UI (botones, avisos, formularios)
const temaMui = createTheme({
  palette: {
    primary: { main: "#008540" },
    secondary: { main: "#d3161d" },
  },
  typography: { fontFamily: '"Poppins", system-ui, sans-serif' },
  shape: { borderRadius: 8 },
  components: {
    MuiButton: {
      defaultProps: { disableElevation: true },
      styleOverrides: { root: { textTransform: "none", fontWeight: 600 } },
    },
  },
});

export default function ThemeProvider({ children }) {
  const [darkMode, setDarkMode] = useState(false);

  // Al abrir la tienda, recupera el tema que la persona eligió la última vez
  useEffect(() => {
    setDarkMode(localStorage.getItem("tema") === "oscuro");
  }, []);

  // Pone o quita la clase que cambia los colores en globals.css
  useEffect(() => {
    document.body.classList.toggle("dark-mode", darkMode);
  }, [darkMode]);

  const toggleTheme = () => {
    localStorage.setItem("tema", darkMode ? "claro" : "oscuro");
    setDarkMode(!darkMode);
  };

  return (
    <ThemeContext.Provider value={{ darkMode, toggleTheme }}>
      <MuiThemeProvider theme={temaMui}>{children}</MuiThemeProvider>
    </ThemeContext.Provider>
  );
}

// Hook personalizado para usar el contexto del tema fácilmente en otros componentes
export function useTheme() {
  const context = useContext(ThemeContext);
  if (context === undefined) {
    throw new Error("useTheme must be used within a ThemeProvider");
  }
  return context;
}
