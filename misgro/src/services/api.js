import axios from "axios";

const baseURL = process.env.NEXT_PUBLIC_API_URL || "https://localhost:7223/api";

// Todas las peticiones a la API salen de aquí
const API = axios.create({
  baseURL: baseURL,
});

// Agrega el token a cada petición
API.interceptors.request.use((config) => {
  if (typeof window !== "undefined") {
    const token = localStorage.getItem("token");
    if (token) {
      config.headers.Authorization = `Bearer ${token}`;
    }
  }
  return config;
});

// Revisa cada respuesta
API.interceptors.response.use(
  (response) => {
    return response;
  },
  (error) => {
    const originalRequest = error.config;

    // En estas rutas el error 401 es normal, por ejemplo cuando la contraseña está mal
    const publicErrorPaths = [
      '/auth/login',
      '/auth/register' 
    ];

    // En las demás, 401 significa que la sesión venció
    if (error.response?.status === 401 && !publicErrorPaths.includes(originalRequest.url)) {
      console.log("Interceptor: 401 Unauthorized en ruta protegida. Despachando evento 'sessionExpired'.");
      
      if (typeof window !== "undefined") {
        window.dispatchEvent(new CustomEvent("sessionExpired"));
      }
      // Se detiene aquí, porque ya sale el aviso
      return new Promise(() => {});
    }

    // Los otros errores los muestra cada página
    return Promise.reject(error);
  }
);

// Dirección de la API sin el "/api" del final. Ahí viven las imágenes (por ejemplo https://localhost:7223/images/...)
const origenApi = baseURL.replace(/\/api\/?$/, "");

// Recibe la imagen de un producto y devuelve la dirección completa para mostrarla
export function urlImagen(imagen) {
  if (!imagen) return "/no-image.png"; // Sin imagen: muestra el dibujo de "sin imagen"
  if (imagen.startsWith("http")) return imagen; // Ya es una dirección completa
  return `${origenApi}${imagen}`; // Es una imagen guardada en la API
}

export default API;
