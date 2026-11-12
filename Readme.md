FASES DEL PROYECTO:

FASE1 - Modelo                                       REALIZADO
  crear TaskTelemetry.cs - campos del dataset de clusteres.

FASE2 - Persistencia                                  REALIZADO
  crear IDataRepository.cs - interfaz de abierto/cerrado.

FASE3 - Repositorios
  implementar conectado y desconectado.
  DisconnectedRepository -> dataset/datatable         REALIZADO
  ConnectedRepository -> EntityFramework Core/SQL     EN PROCESO

FASE4 - Importador
  crear el servicio de lectura e importación del CSV de Kaggle.

FASE5 - Seguridad
  crear controlador de login e integrar JWT en ASP.NET Core.

FASE6 - MCP Completo
  implementar el enrutador MCP (reglas vs LLM) sobre la persistencia real.


¿Cómo se estructura un proyecto en C# / .NET?

En el ecosistema de .NET, el código no se suelta en una sola carpeta. Se organiza mediante tres niveles:
- Solución (.sln): Es el contenedor principal de todo tu proyecto (el equivalente a la carpeta raíz de tu repositorio).
- Proyectos (.csproj): Dentro de la solución creamos subproyectos independientes según su responsabilidad (Backend, Modelos compartidos, Cliente WPF, App MAUI, etc.).
- Archivos de Código (.cs): Dentro de cada subproyecto creamos carpetas y metemos los archivos .cs.


Para nuestro sistema CloudOps Analytics, la estructura de carpetas y archivos para la parte del MCP quedará así:

CloudOpsAnalytics.sln                  <-- La Solución global
│
├── CloudOps.Shared/                   <-- PROYECTO 1: Modelos compartidos
│   └── DTOs/
│       └── McpDtos.cs                 <-- Archivo C# (.cs)
│
├── CloudOps.Backend/                  <-- PROYECTO 2: API REST (Backend Docker)
│   └── Controllers/
│       └── McpController.cs           <-- Archivo C# (.cs)
│
└── CloudOps.Client/                   <-- PROYECTO 3: Lógica común de Clientes
    └── Services/
        └── McpClientService.cs        <-- Archivo C# (.cs)

Paso 1: El archivo de datos compartidos (McpDtos.cs)
- Ubicación: CloudOps.Shared/DTOs/
- Nombre de archivo: McpDtos.cs
- ¿Para qué sirve?: Contiene las estructuras de datos (clases) que el Cliente y el Servidor van a usar para enviarse mensajes JSON. Al estar en un proyecto "Shared" (compartido), ambos lados lo pueden reutilizar sin duplicar código.

Paso 2: El Servidor MCP (McpController.cs)
- Ubicación: CloudOps.Backend/Controllers/
- Nombre de archivo: McpController.cs
- ¿Para qué sirve?: Es un controlador HTTP (ENDPOINT de la API REST en ASP.NET Core). Escucha las peticiones entrantes en la URL del backend (/api/mcp/query), analiza el prompt del usuario y ejecuta la consulta LINQ para filtrar la información.

Paso 3: El Cliente MCP (McpClientService.cs)
- Ubicación: CloudOps.Client/Services/
- Nombre de archivo: McpClientService.cs
- ¿Para qué sirve?: Es la clase que usarán tus aplicaciones frontend (Consola, WPF y MAUI). Se conecta a la URL del backend (http://localhost:5000), le envía la consulta en formato JSON y recibe la respuesta procesada.

-------- SEGURIDAD SQL SERVER --------
Cuando el backend se ejecute en Docker, le pasaremos la contraseña a través del entorno mediante la variable ConnectionStrings__DefaultConnection. ASP.NET Core sustituirá la plantilla vacía por la cadena real en memoria sin guardarla en ningún disco.

--------------------------------------

1. Dejar preparados los paquetes NuGet de SQL Server para el Backend
dotnet add Datatrace.Backend/Datatrace.Backend.csproj package Microsoft.EntityFrameworkCore.SqlServer

2. Herramientas de diseño para migraciones de Base de Datos
dotnet add Datatrace.Backend/Datatrace.Backend.csproj package Microsoft.EntityFrameworkCore.Tools

3. Si abres el archivo Datatrace.Backend/Datatrace.Backend.csproj, verás que se han añadido automáticamente estas dependencias:

<ItemGroup>
  <PackageReference Include="Microsoft.EntityFrameworkCore.SqlServer" Version="8.0.0" />
  <PackageReference Include="Microsoft.EntityFrameworkCore.Tools" Version="8.0.0" />
  <NoWarn>$(NoWarn);NU1902;NU1903</NoWarn> // para que no aparezca el warning de Nu1903 ni NU1903, ya que el paquete está actualizado.
</ItemGroup>

4. En caso de que haya algun warning NU1902 es por la version de Nugget, para actualizarla:
dotnet add Datatrace.Backend/Datatrace.Backend.csproj package System.Security.Cryptography.Pkcs --version 9.0.5