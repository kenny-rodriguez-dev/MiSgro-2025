# Compilación
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS compilacion
WORKDIR /src

# Primero los .csproj, para que Docker guarde los paquetes en caché
COPY Dominio/Dominio.csproj Dominio/
COPY Aplicacion/Aplicacion.csproj Aplicacion/
COPY Infraestructura/Infraestructura.csproj Infraestructura/
COPY Proyecto_ecommerce/Proyecto_ecommerce.csproj Proyecto_ecommerce/
RUN dotnet restore Proyecto_ecommerce

COPY . .
RUN dotnet publish Proyecto_ecommerce -c Release -o /app/publish

# Imagen final: solo lo necesario para ejecutar la API
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS final
WORKDIR /app
COPY --from=compilacion /app/publish .
EXPOSE 8080
ENTRYPOINT ["dotnet", "Proyecto_ecommerce.dll"]
