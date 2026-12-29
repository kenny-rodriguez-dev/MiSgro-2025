"use client";
import React, { createContext, useState, useEffect } from "react";
import { useRouter } from "next/navigation";
import API from "../services/api";

export const AuthContext = createContext();

// Guarda la sesión y la comparte con toda la tienda
export const AuthProvider = ({ children }) => {
  const [user, setUser] = useState(null);
  const [loadingAuth, setLoadingAuth] = useState(true);
  const router = useRouter();

  // Si hay que avisar que la sesión venció
  const [sessionExpiredModalOpen, setSessionExpiredModalOpen] = useState(false);

  useEffect(() => {
    const token = localStorage.getItem("token");
    const userData = localStorage.getItem("userData");

    if (userData) {
      try {
        const parsed = JSON.parse(userData);
        setUser(parsed);
      } catch {
        localStorage.removeItem("userData");
      }
    }

    setLoadingAuth(false);

    // Cuando la sesión vence, cierra la sesión y muestra el aviso
    const handleSessionExpired = () => {
      console.log("AuthContext: Evento 'sessionExpired' recibido. Abriendo modal.");
      logout();
      setSessionExpiredModalOpen(true);
    };

    window.addEventListener("sessionExpired", handleSessionExpired);

    return () => {
      window.removeEventListener("sessionExpired", handleSessionExpired);
    };
  }, []);

  // Inicia sesión
  const login = async (email, password) => {
    try {
      const response = await API.post("/auth/login", { email, password });
      const { token, userData } = response.data;
      localStorage.setItem("token", token);
      localStorage.setItem("userData", JSON.stringify(userData));
      setUser(userData);
      return true;
    } catch (error) {
      return false;
    }
  };

  // Crea la cuenta
  const registerUser = async (payload) => {
    const res = await API.post("/auth/register", payload);
    return res.data; // Indica si falta confirmar el correo
  };

  // Cierra la sesión
  const logout = () => {
    localStorage.removeItem("token");
    localStorage.removeItem("userData");
    setUser(null);
  };

  // Cierra el aviso y lleva a iniciar sesión
  const handleModalCloseAndRedirect = () => {
    setSessionExpiredModalOpen(false);
    router.push("/login");
  };

  return (
    <AuthContext.Provider
      value={{
        user,
        setUser,
        login,
        logout,
        registerUser,
        loadingAuth,
        sessionExpiredModalOpen,
        handleModalCloseAndRedirect,
      }}
    >
      {children}
    </AuthContext.Provider>
  );
};
