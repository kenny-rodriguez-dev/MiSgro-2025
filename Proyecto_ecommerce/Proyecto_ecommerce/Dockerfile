# Compilación
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS compilacion
WORKDIR /src

# Primero el .csproj, para que Docker guarde los paquetes en caché
COPY Proyecto_ecommerce.csproj ./
RUN dotnet restore

COPY . .
RUN dotnet publish -c Release -o /app/publish

# Imagen final: solo lo necesario para ejecutar la API
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS final
WORKDIR /app
COPY --from=compilacion /app/publish .
EXPOSE 8080
ENTRYPOINT ["dotnet", "Proyecto_ecommerce.dll"]
