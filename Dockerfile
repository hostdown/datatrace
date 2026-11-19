# Fase de compilación
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copiar proyectos y restaurar dependencias
COPY ["Datatrace.Shared/Datatrace.Shared.csproj", "Datatrace.Shared/"]
COPY ["Datatrace.Backend/Datatrace.Backend.csproj", "Datatrace.Backend/"]
RUN dotnet restore "Datatrace.Backend/Datatrace.Backend.csproj"

# Copiar el resto del código y compilar el proyecto
COPY . .
WORKDIR "/src/Datatrace.Backend"
RUN dotnet publish -c Release -o /app/publish

# Fase de ejecución (imagen ligera de ASP.NET)
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .

# Exponer el puerto 5000 y configurar la URL de escucha
EXPOSE 5000
ENV ASPNETCORE_URLS=http://+:5000

# Configurar el punto de entrada para la aplicación
ENTRYPOINT ["dotnet", "Datatrace.Backend.dll"]