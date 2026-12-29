"use client";
import React, { createContext, useState, useContext, useEffect } from "react";
import { AuthContext } from "./AuthContext";
import API from "../services/api";

export const CartContext = createContext();

// Guarda el carrito y lo comparte con toda la tienda
export const CartProvider = ({ children }) => {
  const { user } = useContext(AuthContext);
  const [cartItems, setCartItems] = useState([]);

  useEffect(() => {
    if (user) {
      fetchCartFromDB(user.id);
    } else {
      setCartItems([]);
    }
  }, [user]);

  // Trae el carrito de la base de datos
  const fetchCartFromDB = async (userId) => {
    try {
      const res = await API.get(`/cart?userId=${userId}`);
      const mapped = res.data.map((p) => ({
        id: p.productId,
        name: p.name,
        price: p.price,
        imageUrl: p.imageUrl,
        stock: p.stock,
        discountPercent: p.discountPercent,
        isDiscountActive: p.isDiscountActive,
        quantity: p.quantity,
      }));
      setCartItems(mapped);
    } catch (error) {
      console.error("Error al cargar carrito:", error);
    }
  };

  // Agrega un producto
  const addToCart = async (product, quantity = 1) => {
    if (!user) {
        // Sin una sesión iniciada no hace nada
        return;
    }
    try {
      await API.post(`/cart?userId=${user.id}&productId=${product.id}&qty=${quantity}`);
      await fetchCartFromDB(user.id);
    } catch (error) {
      // Si la sesión venció, el aviso sale solo
      console.error("Error al agregar al carrito:", error);
    }
  };

  // Cambia la cantidad
  const updateCartQuantity = async (id, newQuantity) => {
    if (!user) return;
    try {
      await API.put(`/cart?userId=${user.id}&productId=${id}&qty=${newQuantity}`);
      await fetchCartFromDB(user.id);
    } catch (error) {
      console.error("Error al actualizar cantidad:", error);
    }
  };

  // Quita un producto
  const removeFromCart = async (id) => {
    if (!user) return;
    try {
      await API.delete(`/cart?userId=${user.id}&productId=${id}`);
      setCartItems((prev) => prev.filter((item) => item.id !== id));
    } catch (error) {
      console.error("Error al eliminar del carrito:", error);
    }
  };

  // Vacía el carrito
  const clearCart = () => {
    setCartItems([]);
  };

  return (
    <CartContext.Provider
      value={{
        cartItems,
        addToCart,
        updateCartQuantity,
        removeFromCart,
        clearCart,
        fetchCartFromDB,
      }}
    >
      {children}
    </CartContext.Provider>
  );
};
