using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using Microsoft.AspNetCore.Http.Features;
using Proyecto_ecommerce.Data;
using Proyecto_ecommerce.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

// Lee las claves privadas desde appsettings.Secrets.json (ese archivo NO se sube a GitHub)
builder.Configuration.AddJsonFile("appsettings.Secrets.json", optional: true, reloadOnChange: true);
// Las variables de entorno (por ejemplo, las que se ponen en Azure) tienen prioridad sobre el archivo
builder.Configuration.AddEnvironmentVariables();
// Le entrega la configuracion al servicio de correo para que lea de ahi su cuenta y su clave
EmailService.Configurar(builder.Configuration);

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


// Oculta los datos de personas reales a las cuentas de prueba, que son públicas
builder.Services.AddScoped<PrivacidadDemo>();

// El filtro impide que una persona vea o cambie los datos de otra cambiando el userId de la dirección
builder.Services.AddControllers(opciones => opciones.Filters.Add<SoloDatosPropiosFilter>());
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

builder.Services.AddHttpClient();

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
});
builder.Services.AddAuthorization();

var app = builder.Build();

app.MapGet("/routes", (IEnumerable<EndpointDataSource> endpointSources) =>
{
    var endpoints = endpointSources.SelectMany(es => es.Endpoints);
    return Results.Ok(endpoints.Select(e => e.DisplayName).ToList());
});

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
