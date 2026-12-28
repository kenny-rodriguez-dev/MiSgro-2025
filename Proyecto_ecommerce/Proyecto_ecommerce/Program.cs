using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using Microsoft.AspNetCore.Http.Features;
using Aplicacion.CasosDeUso;
using Aplicacion.Puertos.Entrada;
using Aplicacion.Puertos.Salida;
using Infraestructura.Datos;
using Infraestructura.Repositorios;
using Infraestructura.Servicios;
using Proyecto_ecommerce.Errores;
using Proyecto_ecommerce.Filtros;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Globalization;
using System.Text;

// Usa siempre el punto como separador decimal. Sin esto, en una PC en español "49.90" se leería como 4990
CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

var builder = WebApplication.CreateBuilder(args);

// Lee las claves privadas desde appsettings.Secrets.json (ese archivo NO se sube a GitHub)
builder.Configuration.AddJsonFile("appsettings.Secrets.json", optional: true, reloadOnChange: true);
// Las variables de entorno (por ejemplo, las que se ponen en Azure) tienen prioridad sobre el archivo
builder.Configuration.AddEnvironmentVariables();

// Solo en tu computadora (modo Development): si no hay clave JWT, crea una al azar que dura mientras la API está encendida.
// Así cualquiera puede clonar el proyecto y ejecutarlo sin configurar nada. En producción la clave sigue siendo obligatoria.
if (builder.Environment.IsDevelopment() && string.IsNullOrEmpty(builder.Configuration["Jwt:Key"]))
{
    builder.Configuration["Jwt:Key"] = Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(64));
    Console.WriteLine("Aviso: no hay Jwt:Key configurada. Se usa una clave temporal, válida solo en desarrollo.");
}

// La variable ConnectionStrings__DefaultConnection manda sobre cualquier otra cadena guardada en Azure
var cadenaConexion = Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
    ?? builder.Configuration.GetConnectionString("DefaultConnection");

// DbContext
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(
        cadenaConexion,
        // La base gratuita de Azure se duerme cuando nadie la usa: si está despertando, reintenta en vez de mostrar un error
        sql => sql.EnableRetryOnFailure(maxRetryCount: 8, maxRetryDelay: TimeSpan.FromSeconds(15), errorNumbersToAdd: null)));

// Llena la tienda con datos de prueba al arrancar (se apaga con DatosDePrueba:Activo = false)
builder.Services.AddHostedService<SembradoInicial>();

// Aumentar límite de subida
builder.Services.Configure<FormOptions>(options =>
{
    options.MultipartBodyLengthLimit = 200_000_000;
});

// CORS
var frontendOrigin = builder.Configuration["FrontendOrigin"];
if (string.IsNullOrEmpty(frontendOrigin))
{
    Console.WriteLine("Warning: FrontendOrigin not configured in appsettings.json. CORS might not work as expected in production.");
    // Fallback for local development if not set, but ensure it's set for production.
    frontendOrigin = "http://localhost:3000";
}

builder.Services.AddCors(opt =>
{
    opt.AddPolicy("ProductionPolicy", policy => // Renamed for clarity
    {
        policy.WithOrigins(frontendOrigin) // Use configured origin
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});


// Aquí se conecta cada puerto con su adaptador. Es el único lugar que conoce las dos partes

// Puertos de entrada: lo que se puede hacer con la tienda
builder.Services.AddScoped<IAutenticacion, Autenticacion>();
builder.Services.AddScoped<ICuenta, Cuenta>();
builder.Services.AddScoped<ICatalogo, Catalogo>();
builder.Services.AddScoped<ICategorias, Categorias>();
builder.Services.AddScoped<ICarrito, Carrito>();
builder.Services.AddScoped<IPedidos, Pedidos>();
builder.Services.AddScoped<IOpiniones, Opiniones>();
builder.Services.AddScoped<ICupones, Cupones>();
builder.Services.AddScoped<IAjustes, Ajustes>();
builder.Services.AddScoped<IAdministracion, Administracion>();
// Oculta los datos de personas reales a las cuentas de prueba, que son públicas
builder.Services.AddSingleton(new OpcionesDeTienda(EsDemo: builder.Configuration.GetValue<bool>("DatosDePrueba:Activo")));
builder.Services.AddScoped<PrivacidadDemo>();
builder.Services.AddScoped<IPrivacidadDemo>(servicios => servicios.GetRequiredService<PrivacidadDemo>());

// Puertos de salida: base de datos
builder.Services.AddScoped<IUnidadDeTrabajo, UnidadDeTrabajo>();
builder.Services.AddScoped<IRepositorioUsuarios, RepositorioUsuarios>();
builder.Services.AddScoped<IRepositorioDatosDeCliente, RepositorioDatosDeCliente>();
builder.Services.AddScoped<IRepositorioProductos, RepositorioProductos>();
builder.Services.AddScoped<IRepositorioCategorias, RepositorioCategorias>();
builder.Services.AddScoped<IRepositorioCarrito, RepositorioCarrito>();
builder.Services.AddScoped<IRepositorioPedidos, RepositorioPedidos>();
builder.Services.AddScoped<IRepositorioOpiniones, RepositorioOpiniones>();
builder.Services.AddScoped<IRepositorioCupones, RepositorioCupones>();
builder.Services.AddScoped<IRepositorioAjustes, RepositorioAjustes>();

// Puertos de salida: tokens, contraseñas, imágenes, correo y servicios de otras empresas
builder.Services.AddSingleton<IGeneradorDeTokens, TokenService>();
builder.Services.AddSingleton<IProtectorDeClaves, ProtectorDeClaves>();
builder.Services.AddSingleton<IAlmacenDeImagenes, AlmacenDeImagenes>();
builder.Services.AddSingleton<IEmailService, EmailService>();
builder.Services.AddHttpClient<IPayPalService, PayPalService>();
builder.Services.AddHttpClient<IProveedoresExternos, ProveedoresExternos>();

// Convierte los errores en mensajes claros para el cliente
builder.Services.AddExceptionHandler<ManejadorDeErrores>();
builder.Services.AddProblemDetails();

// El filtro impide que una persona vea o cambie los datos de otra cambiando el userId de la dirección
builder.Services.AddControllers(opciones => opciones.Filters.Add<SoloDatosPropiosFilter>())
    .ConfigureApiBehaviorOptions(opciones =>
        // Si faltan datos, responde con un texto, igual que el resto de la API
        opciones.InvalidModelStateResponseFactory = contexto =>
            new BadRequestObjectResult("Revisa estos datos: " + string.Join(", ", contexto.ModelState.Where(d => d.Value!.Errors.Count > 0).Select(d => d.Key.Replace("$.", ""))) + "."));
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "Proyecto E-commerce API", Version = "v1" });
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Description = "JWT Authorization header using the Bearer scheme. Example: \"Authorization: Bearer {token}\"",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.ApiKey,
        Scheme = "Bearer"
    });
    c.AddSecurityRequirement(new OpenApiSecurityRequirement()
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                },
                Scheme = "oauth2",
                Name = "Bearer",
                In = ParameterLocation.Header,
            },
            new List<string>()
        }
    });
});

var jwtKey = builder.Configuration["Jwt:Key"];
if (string.IsNullOrEmpty(jwtKey) || jwtKey.Length < 32)
{
    // Si falta la clave, la aplicacion se detiene: es mas seguro que usar una clave que todos conocen
    throw new InvalidOperationException("Falta Jwt:Key (minimo 32 caracteres). Ponla en appsettings.Secrets.json o en una variable de entorno.");
}

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = builder.Configuration["Jwt:Issuer"],
        ValidAudience = builder.Configuration["Jwt:Audience"],
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
    };
    options.Events = new JwtBearerEvents
    {
        // Un token dura una hora. Si en ese tiempo la persona elimina su cuenta o cambia su rol, el token deja de servir
        OnTokenValidated = async contexto =>
        {
            var autenticacion = contexto.HttpContext.RequestServices.GetRequiredService<IAutenticacion>();
            _ = int.TryParse(contexto.Principal?.FindFirst("userId")?.Value, out var id);
            var rol = await autenticacion.RolVigenteAsync(id);
            if (rol == null || !contexto.Principal!.IsInRole(rol)) contexto.Fail("La sesión ya no es válida.");
        },
    };
});
builder.Services.AddAuthorization();

var app = builder.Build();

app.UseExceptionHandler();

// Ruta sencilla para saber si la API está encendida
app.MapGet("/health", () => Results.Ok(new { estado = "ok" }));

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseCors("ProductionPolicy"); // Use the named policy
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

Console.WriteLine("Aplicación .NET iniciada. Entorno: " + app.Environment.EnvironmentName);
Console.WriteLine($"CORS policy configured for origin: {frontendOrigin}");
app.Run();

// Permite que el proyecto de pruebas encienda la API
public partial class Program { }
