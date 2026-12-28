// Página de privacidad: explica qué datos guarda la demo y quién puede verlos
import Breadcrumb from "../../components/Breadcrumb";

// Título que aparece en la pestaña del navegador
export const metadata = {
  title: "Política de privacidad | MiSgro",
};

// Cada bloque tiene un título y una lista de frases. Para cambiar el texto, edita solo esta lista
const bloques = [
  {
    titulo: "Qué es MiSgro",
    textos: [
      "MiSgro es un proyecto de demostración hecho por Kenny Rodríguez. No es una tienda real: no se cobra ni se entrega ningún producto.",
      "Por eso, no escribas datos de tarjetas reales ni direcciones verdaderas. Para probarla puedes usar las cuentas de prueba de la pantalla de inicio de sesión.",
    ],
  },
  {
    titulo: "Qué datos se guardan",
    textos: [
      "Al registrarte: tu nombre, tu apellido, tu correo y tu contraseña cifrada.",
      "Si entras con Google: el nombre, el apellido y el correo de tu cuenta. MiSgro no recibe tu contraseña de Google.",
      "Si haces un pedido de prueba: los datos de envío, de facturación y de contacto que escribas. De una tarjeta solo se guardan los cuatro últimos números y la fecha de vencimiento, y solo si eliges guardarla. Si pagas con PayPal, el pago se hace en la página de PayPal en modo de prueba.",
      "Si dejas una opinión: las estrellas, el comentario y la foto. Se publican con tu nombre y la inicial de tu apellido.",
      "En tu navegador se guarda tu sesión para que no tengas que entrar en cada página.",
    ],
  },
  {
    titulo: "Para qué se usan",
    textos: [
      "Para que funcionen tu cuenta, tu carrito y tus pedidos, y para enviarte los correos de la tienda: código para confirmar tu cuenta, bienvenida, código para cambiar la contraseña y avisos de tus pedidos.",
      "No se venden ni se usan para publicidad.",
    ],
  },
  {
    titulo: "Quién puede verlos",
    textos: [
      "Las cuentas de prueba Supervisor y Admin son públicas. Desde ellas se ven los pedidos, pero los datos personales de quienes se registran aparecen ocultos.",
      "El autor del proyecto puede ver la base de datos. La demo está alojada en Microsoft Azure y los correos se envían con Gmail.",
    ],
  },
  {
    // El "id" permite enlazar directo a esta parte: /privacidad#borrar-datos
    id: "borrar-datos",
    titulo: "Cómo borrar tus datos",
    textos: [
      "1. Inicia sesión, abre tu menú y entra en Mis Datos. Ahí está el botón Eliminar mi cuenta.",
      "2. Se borran tus datos, direcciones, métodos de pago, favoritos y opiniones. Tus pedidos se conservan sin ningún dato tuyo.",
      "3. Si entraste con Google, también puedes quitar el permiso de MiSgro desde la configuración de tu cuenta de Google.",
      "4. Si no puedes entrar a tu cuenta, escribe al correo de contacto y se borrará a mano.",
    ],
  },
  {
    titulo: "Contacto",
    textos: ["Para cualquier otra pregunta, escribe a kennyrodriguezm2017@gmail.com."],
  },
];

export default function PrivacidadPage() {
  return (
    <section className="max-w-3xl mx-auto p-4">
      {/* Ruta de navegación: Inicio / Política de privacidad */}
      <Breadcrumb items={[{ label: "Inicio", href: "/" }, { label: "Política de privacidad" }]} />

      {/* Tarjeta blanca con el texto, igual que en las demás páginas */}
      <article className="bg-white text-gray-800 rounded-lg shadow-md p-6 md:p-8">
        <h1 className="text-3xl font-bold mb-2">Política de privacidad</h1>
        <p className="text-sm text-gray-500 mb-6">Última actualización: 28 de diciembre de 2026</p>

        {/* Recorre la lista de arriba y dibuja cada bloque */}
        {bloques.map((bloque) => (
          <div key={bloque.titulo} id={bloque.id} className="mb-6 scroll-mt-24">
            <h2 className="text-xl font-semibold mb-2 text-[#008540]">{bloque.titulo}</h2>
            {bloque.textos.map((texto) => (
              <p key={texto} className="mb-2 leading-relaxed">{texto}</p>
            ))}
          </div>
        ))}
      </article>
    </section>
  );
}
