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
      "Si entras con Google o Facebook: el nombre, el apellido y el correo de esa cuenta. MiSgro no recibe tu contraseña de Google ni de Facebook, y no publica nada en tu nombre.",
      "Si haces un pedido de prueba: los datos de envío, de facturación y de contacto que escribas. De una tarjeta solo se guardan los cuatro últimos números y la fecha de vencimiento.",
      "En tu navegador se guarda tu sesión para que no tengas que entrar en cada página.",
    ],
  },
  {
    titulo: "Para qué se usan",
    textos: [
      "Para que funcionen tu cuenta, tu carrito y tus pedidos, y para enviarte los correos de la tienda: bienvenida, código para cambiar la contraseña y avisos de tus pedidos.",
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
    // El "id" permite enlazar directo a esta parte: /privacidad#borrar-datos (Facebook lo pide)
    id: "borrar-datos",
    titulo: "Cómo borrar tus datos",
    textos: [
      "1. Escribe a kennyrodriguezm2017@gmail.com con el asunto \"Borrar mis datos de MiSgro\", desde el mismo correo con el que entraste a la tienda.",
      "2. Se borrarán tu cuenta, tus pedidos y los datos que escribiste, y recibirás una respuesta cuando esté hecho.",
      "3. Si entraste con Google o Facebook, también puedes quitar el permiso de MiSgro desde la configuración de esa cuenta.",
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
        <p className="text-sm text-gray-500 mb-6">Última actualización: 25 de diciembre de 2026</p>

        {/* Recorre la lista de arriba y dibuja cada bloque */}
        {bloques.map((bloque) => (
          <div key={bloque.titulo} id={bloque.id} className="mb-6 scroll-mt-24">
            <h2 className="text-xl font-semibold mb-2 text-[#009246]">{bloque.titulo}</h2>
            {bloque.textos.map((texto) => (
              <p key={texto} className="mb-2 leading-relaxed">{texto}</p>
            ))}
          </div>
        ))}
      </article>
    </section>
  );
}
