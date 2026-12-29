import "./globals.css";
import { AuthProvider } from "../context/AuthContext";
import { CartProvider } from "../context/CartContext";
import { WishlistProvider } from "../context/WishlistContext";
import { AvisoProvider } from "../context/AvisoContext";
import ThemeProvider from "./theme-provider";
// Menú, pie de página y contenido
import ClientLayoutWrapper from "../components/ClientLayoutWrapper";

// Título y descripción de la página
export const metadata = {
  title: "MiSgro",
  description: "Tienda en línea de demostración con catálogo, carrito, pedidos y panel de administración. Hecha con Next.js y ASP.NET Core.",
};

// Estructura que usan todas las páginas
export default function RootLayout({ children }) {
  return (
    <html lang="es">
      <head>
        <meta name="viewport" content="width=device-width, initial-scale=1.0" />
        <link
          rel="stylesheet"
          href="https://fonts.googleapis.com/css2?family=Poppins:wght@400;500;600;700&display=swap"
        />
      </head>
      <body className="min-h-screen flex flex-col font-sans">
        <ThemeProvider>
          <AuthProvider>
            <CartProvider>
              <WishlistProvider>
                {/* Aquí van el menú, la página y el pie */}
                <AvisoProvider>
                  <ClientLayoutWrapper>
                    {children}
                  </ClientLayoutWrapper>
                </AvisoProvider>
              </WishlistProvider>
            </CartProvider>
          </AuthProvider>
        </ThemeProvider>
      </body>
    </html>
  );
}
