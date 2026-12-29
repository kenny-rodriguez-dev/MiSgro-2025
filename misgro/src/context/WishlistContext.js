"use client";
import React, { createContext, useState, useContext, useEffect } from "react";
import { AuthContext } from "./AuthContext";
import API from "../services/api";

export const WishlistContext = createContext();

// Guarda los favoritos y los comparte con toda la tienda
export const WishlistProvider = ({ children }) => {
  const { user } = useContext(AuthContext);
  const [wishlistItems, setWishlistItems] = useState([]);

  useEffect(() => {
    if (user) {
      fetchWishlistFromDB(user.id);
    } else {
      setWishlistItems([]);
    }
  }, [user]);

  // Trae los favoritos de la base de datos
  const fetchWishlistFromDB = async (userId) => {
    try {
      const res = await API.get(`/wishlist?userId=${userId}`);
      setWishlistItems(res.data);
    } catch (error) {
      console.error("Error al cargar wishlist:", error);
    }
  };

  // Agrega un favorito
  const addToWishlist = async (product) => {
    if (!user) {
        // Sin una sesión iniciada no hace nada
        return;
    }
    try {
      await API.post(`/wishlist?userId=${user.id}&productId=${product.id}`);
      await fetchWishlistFromDB(user.id);
    } catch (error) {
      // Si la sesión venció, el aviso sale solo
      console.error("Error al agregar a wishlist:", error);
    }
  };

  // Quita un favorito
  const removeFromWishlist = async (id) => {
    if (!user) return;
    try {
      await API.delete(`/wishlist?userId=${user.id}&productId=${id}`);
      setWishlistItems((prev) => prev.filter((item) => item.id !== id));
    } catch (error) {
      console.error("Error al eliminar de wishlist:", error);
    }
  };

  const clearWishlist = () => {
    setWishlistItems([]);
  };

  return (
    <WishlistContext.Provider
      value={{ wishlistItems, addToWishlist, removeFromWishlist, clearWishlist }}
    >
      {children}
    </WishlistContext.Provider>
  );
};
