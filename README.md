# MiSgro: tienda en línea full-stack

Prototipo de comercio electrónico con catálogo, carrito, pedidos, panel de administración y métricas. El front-end está hecho con **Next.js y React**, y la API con **ASP.NET Core (.NET 9)**, **Entity Framework Core** y **SQL Server**.

**Demo en vivo:** https://misgro-app-erbpecfqf8cpeafd.brazilsouth-01.azurewebsites.net

> La demo usa los planes gratuitos de Azure, que se apagan cuando nadie los usa. La primera visita puede tardar alrededor de un minuto en responder.

---

## Pruébala en un minuto

En la pantalla **Iniciar Sesión** hay un botón para entrar con cada cuenta de prueba. También puedes escribir los datos a mano:

| Rol | Correo | Contraseña | Qué puedes ver |
| --- | --- | --- | --- |
| Cliente | `cliente@misgro.test` | `Demo2026!` | Carrito, favoritos, compra simulada e historial de pedidos |
| Supervisor | `supervisor@misgro.test` | `Demo2026!` | Gestión de pedidos y panel de métricas |
| Admin | `admin@misgro.test` | `Demo2026!` | Productos, categorías, descuentos, IVA, envío e impuestos |

* Las cuentas de prueba son públicas y compartidas. **No escribas datos personales reales en la demo.**
* El pago es simulado: no se cobra nada. Si la pantalla pide una tarjeta, escribe datos inventados.
* Para ver los correos de la tienda, regístrate con un correo tuyo.

---

## Datos de prueba automáticos

Al arrancar, la API prepara la tienda por sí sola:

* Crea la base de datos y sus tablas si todavía no existen.
* Agrega 3 usuarios, 5 categorías, 18 productos con imagen, 8 pedidos, 2 cupones y 3 opiniones de ejemplo.
* Si la base es de una versión anterior, le agrega las columnas y tablas que falten, sin borrar nada.
* Restaura las cuentas de prueba y repone los productos agotados o borrados.

Se puede ejecutar muchas veces sin duplicar nada. El código está en `Proyecto_ecommerce/Infraestructura/Datos/DatosDePrueba.cs`. Para apagarlo, cambia `DatosDePrueba:Activo` a `false` en `appsettings.json`.

---

## Características

* **Usuarios y roles:** registro con código de confirmación por correo, inicio de sesión con JWT o con Google y permisos para Cliente, Supervisor y Admin.
* **Mi cuenta:** cada persona puede cambiar sus datos, recuperar su contraseña con un código o eliminar su cuenta.
* **Catálogo:** búsqueda, filtro por categoría, orden, favoritos y varias imágenes por producto.
* **Opiniones:** estrellas, comentario y foto. Solo puede opinar quien compró el producto.
* **Carrito y cupones:** el total lo calcula la API, así el carrito, el pago y el pedido siempre muestran lo mismo.
* **Pedidos:** IVA, envío, descuentos e impuestos extra. Cada pedido guarda su desglose y se puede descargar un comprobante en PDF.
* **Stock seguro:** si dos personas compran la última unidad a la vez, solo una lo logra. Al cancelar un pedido, los productos regresan al stock.
* **Panel:** productos, categorías, cupones, impuestos, ingresos, los más vendidos y los que se están agotando.
* **Correos automáticos:** confirmación, bienvenida, compra, envío y cancelación.
* **Diseño adaptable** a computadora y celular, con modo claro y oscuro.

**Cupones para probar:** `BIENVENIDA10` (10%) y `AHORRA20` (20% desde $100).

---

## Tecnologías

| Parte | Herramientas |
| --- | --- |
| Front-end | Next.js 15, React 19, MUI, Tailwind CSS 4, Axios, Chart.js, SunEditor |
| Back-end | ASP.NET Core (.NET 9), Entity Framework Core 9, JWT, BCrypt.Net, MailKit |
| Base de datos | SQL Server (Azure SQL en la demo) |
| Pruebas | xUnit, GitHub Actions |
| Despliegue | Azure App Service, Docker |

---

## Arquitectura de la API

La API usa **arquitectura hexagonal** (puertos y adaptadores). La idea es que las reglas de la tienda estén en el centro y no dependan de la base de datos, del correo ni de PayPal.

```
Proyecto_ecommerce/
├── Dominio/              Entidades y reglas: cálculo del pedido, cupones, contraseñas
├── Aplicacion/
│   ├── Puertos/Entrada/  Lo que se puede hacer con la tienda (interfaces)
│   ├── Puertos/Salida/   Lo que la tienda necesita de afuera (interfaces)
│   ├── CasosDeUso/       Comprar, registrarse, opinar, cancelar un pedido...
│   └── Correos/          Contenido de los correos
├── Infraestructura/      Adaptadores de salida: SQL Server, Gmail, PayPal, Google, imágenes
├── Proyecto_ecommerce/   Adaptador de entrada: los controladores y Program.cs
└── Proyecto_ecommerce.Pruebas/
```

Por ejemplo, al comprar:

```
OrdersController → IPedidos → Pedidos → IPayPalService → PayPalService → PayPal
  (adaptador)      (puerto)   (reglas)     (puerto)       (adaptador)
```

* `Pedidos` sabe que tiene que cobrar, pero no sabe que es PayPal. Para usar otro medio de pago se crea otra clase que cumpla `IPayPalService` y se cambia una línea en `Program.cs`.
* Por eso mismo las pruebas pueden usar un PayPal y un correo falsos.
* `Aplicacion` solo tiene referencia a `Dominio`. Si alguien intenta usar la base de datos dentro de una regla, el proyecto no compila.

---

## Ejecutarlo con Docker

Es la forma más rápida. Solo necesitas Docker:

```bash
docker compose up --build
```

Abre http://localhost:3000. La primera vez tarda unos minutos, porque descarga SQL Server.

---

## Ejecutarlo en tu computadora

**Necesitas:** .NET SDK 9, Node.js 20 o superior y SQL Server LocalDB (se instala con Visual Studio).

### 1. API

```bash
cd Proyecto_ecommerce/Proyecto_ecommerce
dotnet dev-certs https --trust
dotnet run --launch-profile https
```

La primera vez crea la base de datos con los datos de prueba, así que no hace falta ejecutar ningún script. La API queda en `https://localhost:7223/api`.

En Visual Studio, abre `Proyecto_ecommerce.sln`, elige el perfil **https** y presiona **F5**.

### 2. Front-end

En otra terminal:

```bash
cd misgro
npm install
npm run dev
```

Abre http://localhost:3000 y entra con una cuenta de prueba.

---

## Pruebas automáticas

En `Proyecto_ecommerce/Proyecto_ecommerce.Pruebas` están las pruebas de lo más delicado: el cálculo de los pedidos, los cupones, el stock, las opiniones y las cuentas.

```bash
dotnet test Proyecto_ecommerce/Proyecto_ecommerce.sln
```

Usan SQL Server LocalDB. También se ejecutan solas en GitHub cada vez que subo un cambio, junto con la compilación de la tienda y de Docker.

---

## Configuración opcional

Las claves privadas van en `Proyecto_ecommerce/Proyecto_ecommerce/appsettings.Secrets.json`, un archivo que Git ignora. Solo agrega lo que vayas a usar:

```json
{
  "ConnectionStrings": { "DefaultConnection": "tu cadena de conexión" },
  "Jwt": { "Key": "una clave aleatoria de 32 caracteres o más" },
  "Email": { "Usuario": "tu-correo@gmail.com", "Clave": "tu contraseña de aplicación" },
  "Authentication": {
    "Google": { "ClientSecret": "..." },
    "Facebook": { "ClientSecret": "..." }
  },
  "PayPal": { "ClientId": "...", "Secret": "..." }
}
```

* **Sin `Jwt:Key`**, la API crea una clave temporal en desarrollo. En producción es obligatoria.
* **Sin `Email`**, la tienda funciona igual, pero no envía correos ni pide confirmar la cuenta.
* **Sin `PayPal`**, ese pago es simulado. Con las claves de prueba (sandbox) de PayPal Developer aparece su botón oficial, que tampoco cobra dinero real.
* **Google y Facebook** necesitan claves propias y su dirección de retorno registrada en cada proveedor.

### El botón de Facebook

En la demo dejé oculto el botón para entrar con Facebook. Meta solo permite abrirlo a todo el mundo si tienes un negocio registrado, y este es un proyecto personal. El código sigue en el proyecto y se puede probar en tu computadora:

1. Crea el archivo `misgro/.env.local` si todavía no existe.
2. Agrega esta línea: `NEXT_PUBLIC_FACEBOOK_LOGIN=true`
3. Vuelve a ejecutar `npm run dev` y el botón va a aparecer en **Iniciar Sesión**.

Para entrar de verdad necesitas crear tu propia aplicación en Meta y poner su clave en `appsettings.Secrets.json`.

### Si la API está en otra dirección

Escribe estas dos líneas en `misgro/.env.local`:

```
NEXT_PUBLIC_API_URL=https://localhost:7223/api
NEXT_PUBLIC_FRONTEND_URL=http://localhost:3000
```

---

## Autor

**Kenny Rodríguez** · [LinkedIn](https://www.linkedin.com/in/kennyrodriguezm/) · [GitHub](https://github.com/kenny-rodriguez-dev)
