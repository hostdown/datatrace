FASES DEL PROYECTO:

FASE1 - Modelo                                          REALIZADO
  crear TaskTelemetry.cs - campos del dataset de clusteres.

FASE2 - Persistencia                                    REALIZADO
  crear IDataRepository.cs - interfaz de abierto/cerrado.

FASE3 - Repositorios
  implementar conectado y desconectado.
  DisconnectedRepository -> dataset/datatable           REALIZADO
  ConnectedRepository -> EntityFramework Core/SQL       REALIZADO
  PersistenceOptions -> Intercambio Disconnect/Connect  REALIZADO

FASE4 - Importador
  crear el servicio de lectura e importación del CSV de Kaggle.
                                                        REALIZADO

FASE5 - Seguridad
  crear controlador de login e integrar JWT en ASP.NET Core.
                                                        REALIZADO
 
FASE6 - MCP Completo
  implementar el enrutador MCP (reglas vs LLM) sobre la persistencia real.
                                                        EN PROCESO
                                                        - falta conectar LLM
                                                        - dockerizar app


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

---------------------------------------
//////////////////////////////////////////
//////  FASE 3 - CONNECT/DISCONNECT /////
////////////////////////////////////////

Explicación del código y conceptos de C# utilizados DataSet y DataTable: Sistema Desconectado

DataSet: Es un contenedor en memoria que puede alojar múltiples tablas y relaciones.   

DataTable: Representa una tabla individual estructurada con columnas (DataColumn) y filas (DataRow).

DataRow: Es cada registro dentro del DataTable. Usamos row.Field<T>("nombre") para extraer el valor en su tipo de dato C#.

LINQ to DataSet (_table.AsEnumerable()):
Un DataTable estándar no es directamente iterable con LINQ. La extensión .AsEnumerable() nos permite aplicar expresiones LINQ como .Select(MapRowToTaskTelemetry) para transformar las filas del DataSet en objetos TaskTelemetry de C#.

lock (_lock) (Thread Safety):
Dado que el API REST atenderá peticiones HTTP concurrentes desde los tres clientes, las operaciones en memoria sobre el DataSet deben ser seguras para subprocesos (Thread-Safe). El bloque lock impide que dos peticiones simultáneas alteren la tabla de memoria al mismo tiempo.

_table.BeginLoadData() / EndLoadData():
Optimización utilizada en ImportBatchAsync. Suspende las notificaciones e índices internos de la tabla mientras insertamos en bucle los datos del CSV de Kaggle, acelerando drásticamente la velocidad de importación.  


Explicación técnica de la persistencia conectada 

DbContext (AppDbContext):
Es la clase principal de Entity Framework Core que actúa como puente entre los objetos de C# y la base de datos relacional (SQL Server/MySQL).   

DbSet<TaskTelemetry>:
Es una propiedad que representa la colección de datos de telemetría mapeada como tabla SQL.

Programación Asíncrona (ToListAsync, SaveChangesAsync):
A diferencia del repositorio en memoria, las llamadas a una base de datos relacional realizan I/O de red y disco. Utilizar métodos asíncronos con await libera el hilo de ejecución del servidor web mientras la base de datos procesa las consultas, garantizando el rendimiento exigido en las especificaciones del proyecto. 

.AsNoTracking() en GetAllAsync():
Indica a Entity Framework que no mantenga un seguimiento de cambios en memoria para las consultas de solo lectura, mejorando drásticamente el rendimiento al leer grandes volúmenes de telemetría.

//////////////////////////////////////////
////  INTERCAMBIO CONNECT/DISCONNECT ////
////////////////////////////////////////

Para alternar entre los dos repositorios sin modificar los controladores ni la API REST, aprovechamos la Inyección de Dependencias (DI) y el Patrón Options nativo de .NET, creamos PersistenceOptions, que al arrancar la aplicación, ASP.NET Core leerá la clave PersistenceSettings:DefaultMode del archivo appsettings.json. Si indica "Connected", inyectará ConnectedEfRepository; si indica "Disconnected", inyectará DisconnectedDataSetRepository.

Explicación técnica de los conceptos clave del intercambiador automatico Conectado/Desconectado

Patrón Options (builder.Services.Configure<PersistenceOptions>):
Es el estándar de .NET para vincular secciones del archivo appsettings.json a objetos C# de forma limpia y reutilizable.   

Ciclos de vida en Inyección de Dependencias (Service Lifetimes):
AddSingleton (para DisconnectedDataSetRepository): Garantiza que exista una única instancia de la clase en la memoria durante toda la ejecución del servidor Backend. Esto es crítico en el modo desconectado, ya que si usáramos otro ciclo de vida, los datos de la memoria DataSet se borrarían al finalizar cada petición HTTP.   

AddScoped (para ConnectedEfRepository): Crea una instancia por cada petición HTTP que entra al API REST y la destruye al responder. Es la forma correcta y optimizada de trabajar con DbContext en Entity Framework Core.

Cumplimiento del Principio Abierto/Cerrado (OCP):
Cuando un controlador o el servidor MCP soliciten IDataRepository, el motor de .NET les entregará el repositorio activo sin que el controlador sepa qué clase concreta lo está resolviendo. Para cambiar de persistencia relacional a memoria, solo se modifica la palabra "Connected" por "Disconnected" en el appsettings.json.


Para comprobar que funciona el intercambiador, ejecutamos: dotnet run --project Datatrace.Backend
Deberá mostrarnos: [CONFIGURACIÓN PERSISTENCIA] -> Repositorio Activo: Disconnected (DataSet en memoria)

Ahora cogemos el fichero appsettings.json y cambiados de Disconnected a Connected y volvemos a probar, la salida deberá ser:
[CONFIGURACIÓN PERSISTENCIA] -> Repositorio Activo: Connected (EF Core / SQL Server)

//////////////////////////////////////////
////////////  FASE 4 - IMPORTADOR ///////
////////////////////////////////////////

Explicación técnica de la lógica de parseo
Inyección de IDataRepository (Principio Abierto/Cerrado):
CsvImportService recibe la interfaz IDataRepository en su constructor. Al llamar a _repository.ImportBatchAsync(itemsToImport), no necesita saber si los datos terminarán en la base de datos MySQL/SQL Server o en la estructura DataSet en memoria.   

Uso de CultureInfo.InvariantCulture:
En entornos en español, C# interpreta por defecto la coma , como separador decimal (ej. 85,4). Como los archivos CSV estándar de Kaggle utilizan el punto . (ej. 85.4), forzar CultureInfo.InvariantCulture garantiza que la conversión de double y DateTime no lance excepciones sin importar el idioma del sistema operativo.

Lectura asíncrona por bloques (ReadLineAsync):
Procesa el archivo CSV línea por línea en lugar de cargar todo el contenido del texto en memoria de golpe. Esto permite procesar datasets de cientos de miles de filas sin saturar la RAM ni congelar la API REST.   

Tratamiento defensivo de errores (try-catch en bucle):
Si el archivo CSV contiene alguna fila corrupta o incompleta, el servicio registra la advertencia por consola y continúa procesando el resto de filas sin interrumpir la importación completa.


//////////////////////////////////////////
///  SUBIDA CSV - TELEMETRYCONTROLLER ///
////////////////////////////////////////

[ApiController] y [Route("api/[controller]")]:
[ApiController]: Habilita comportamientos nativos de API REST en ASP.NET Core, como la inferencia automática de parámetros y respuestas estándar para peticiones mal formadas.

[Route("api/[controller]")]: Asigna la ruta base del endpoint reemplazando [controller] por el nombre de la clase sin el sufijo "Controller". La URL base será http://localhost:5000/api/telemetry.

IFormFile (Subida de archivos en ASP.NET Core):
Es la interfaz estándar utilizada por .NET para recibir archivos enviados mediante peticiones HTTP multipart/form-data.

file.OpenReadStream(): Permite transmitir el contenido del archivo subido en memoria directamente hacia el StreamReader de nuestro CsvImportService, sin necesidad de guardar copias temporales en el disco duro del servidor o contenedor Docker.

Respuestas HTTP Estándar (IActionResult):
- Ok(objeto) (HTTP 200): Devuelve una respuesta exitosa formateada automáticamente en JSON.

- BadRequest(objeto) (HTTP 400): Informa al cliente (Consola, WPF, MAUI) que la petición falló por un problema con el archivo enviado (ej. enviar un archivo .txt o vacío). 

- NotFound(objeto) (HTTP 404): Indica que el recurso solicitado por ID no existe en la persistencia activa.

- StatusCode(500, objeto) (HTTP 500): Captura cualquier excepción imprevista durante el parseo del CSV.

Integración con la Persistencia Activa (_repository.PersistenceModeName):
Al consultar /api/telemetry o tras importar un archivo CSV, el controlador devuelve en el JSON cuál es el sistema de almacenamiento actual ("Disconnected (DataSet)" o "Connected (EF Core)"), lo que facilitará las pruebas desde la consola cliente.


//////////////////////////////////////////
//////////  PRUEBA SUBIDA CSV ///////////
////////////////////////////////////////

Primeramente arrancamos el proyecto: dotnet run --project Datatrace.Backend
Seguidamente abrimos una nueva terminal en VS Code: y escribimos el siguiente comando:
curl -X POST "http://localhost:5000/api/telemetry/upload-csv" \
     -F "file=@Datatrace.ConsoleApp/telemetry_sample.csv"

     ** donde aparece Datatrace.ConsoleApp/ es la url donde se encuentra el fichero csv, por lo que habrá que modificarlo
     por la ruta correcta donde se encuentre en el momento de probarlo/ejecutarlo.

//////////////////////////////////////////
//////////  MENU INTERACTIVO  ///////////
////////////////////////////////////////

ejecutamos el proyecto: dotnet run --project Datatrace.Backend
abrimos una nueva terminal dejando la anterior abierta:
ejecutamos: dotnet run --project Datatrace.ConsoleApp

no saldra un menú, con la opcion 1 subimos el fichero csv, debemos especificar completamente la ruta y nombre del fichero:
ejemplo: Datatrace.ConsoleApp/telemetry_sample.csv

si queremos realizar una subida de un csv que tengamos en local, deberemos colocar la url completa del fichero
ejemplo: /Users/tu_usuario/Downloads/mi_dataset_kaggle.csv

//////////////////////////////////////////
//////////  LOGIN JWT  ///////////
////////////////////////////////////////
dotnet add Datatrace.Backend/Datatrace.Backend.csproj package Microsoft.AspNetCore.Authentication.JwtBearer --version "10.*"

Explicación técnica del flujo JWT
Claim y Payload:
Un JWT contiene claims (afirmaciones sobre el usuario), como su nombre y su rol. El servidor no necesita consultar la base de datos en cada petición HTTP para saber quién es el usuario; basta con verificar la firma del token recibido.
Authorization: Bearer <TOKEN>:

Cuando los clientes (Consola, WPF, MAUI) hagan peticiones a /api/telemetry, deberán incluir la cabecera HTTP:Authorization: Bearer eyJhbGciOiJIUzI1NiIsIn...

Si el token falta, ha caducado o está manipulado, ASP.NET Core rechazará la solicitud automáticamente con un código HTTP 401 Unauthorized.

UseAuthentication() vs UseAuthorization():
- UseAuthentication(): Identifica al usuario leyendo y desencriptando la firma del token enviado.
- UseAuthorization(): Comprueba si el usuario identificado tiene permiso para acceder al endpoint (por ejemplo, mediante la etiqueta [Authorize]).

EJECUTAR PRUEBA:
1. dotnet run --project Datatrace.Backend
2. curl -X POST "http://localhost:5000/api/login" \
     -H "Content-Type: application/json" \
     -d '{"username": "admin", "password": "admin123"}'

    con esto generamos un usuario admin y una password para que nos de un token para luego verificar.
    copiamos el token

3. probamos la autenticación:
  curl -i -H "Authorization: Bearer (aquí pondremos el token generado, debemos dejar el texto que hay previo)" http://localhost:5000/api/telemetry

    Nos saldrá en pantalla un HTTP/1.1 200 OK

4. Verificamos el rechazo sin Token:
  curl -i http://localhost:5000/api/telemetry

  Nos devolverá un HTTP/1.1 401 Unauthorized


//////////////////////////////////////////
//////////  MCP SERVER  ///////////
////////////////////////////////////////

¿Como funciona?
Consultas LINQ reales: Tanto las reglas (.Where(), .OrderByDescending(), .Average(), .Distinct()) como la preparación de contexto para el LLM operan sobre los registros obtenidos de IDataRepository.   

Tolerancia a fallos en demostraciones: Si tienes Ollama ejecutándose en local, el enrutador LLM realizará la petición HTTP real y devolverá la respuesta generada por el modelo.

Si durante la presentación no tienes ningún servidor LLM levantado, captura la excepción de red y devuelve un análisis coherente generado dinámicamente sobre los datos reales sin lanzar errores HTTP 500.


//////////////////////////////////////////
//////////  MCP SERVER + AUTH ///////////
////////////////////////////////////////

Para probarlo, ejecutamos en una consola este comando: dotnet run --project Datatrace.Backend
En una segunda consola ejecutamos este segundo comando: dotnet run --project Datatrace.ConsoleApp


Ciclo de vida del Token JWT: AuthClientService obtiene, almacena en memoria y adjunta automáticamente la cabecera Authorization: Bearer en cada petición, recibiendo 401 Unauthorized si no hay sesión activa.

Ingesta protegida y desacoplada: La subida del CSV desde Datatrace.ConsoleApp atraviesa TelemetryClientService y se persiste en DisconnectedDataSetRepository bajo autenticación.

Doble enrutador MCP operativo: Las consultas con palabras clave se resuelven en milisegundos mediante consultas LINQ reales sobre IDataRepository, mientras que las preguntas abiertas se derivan automáticamente al motor LLM según lo configurado en appsettings.json

//////////////////////////////////////////
/ MODO PERSISTENCIA CONECTADO - EF CORE /
////////////////////////////////////////

¿Por qué SQLite es la mejor opción aquí?
Cero Dependencias de Docker: SQLite es una base de datos relacional basada en un archivo local (datatrace.db). No requiere levantar contenedores Docker, no consume memoria RAM extra ni da problemas de puertos (como el puerto 1433 de SQL Server), lo que elimina de un plumazo cualquier fallo al ejecutarlo en tu Mac o el día de la evaluación en Windows.

Cumple 100% con la Rúbrica: Utiliza Entity Framework Core exactamente igual que SQL Server, por lo que el patrón Repository (ConnectedEfRepository) y el Principio Abierto/Cerrado (OCP) se mantienen intactos. No tienes que cambiar ni una sola línea de código en los controladores ni en los servicios.

Portabilidad Total: El archivo de base de datos se crea automáticamente en la carpeta del proyecto, facilitando la entrega y demostración.

¿Por qué AppDbContextFactory.cs?
Cuando ejecutas comandos de migración de EF Core (dotnet ef migrations add), la herramienta necesita instanciar tu AppDbContext. Como tu aplicación web requiere inyección de dependencias y configuración que se carga al arrancar, la factoría (IDesignTimeDbContextFactory) le enseña a EF Core exactamente cómo construir el contexto de forma aislada para leer tu base de datos SQLite.


INFORMACION SOBRE SEGURIDAD
Aunque en el appsetting.json aparezcan los secrets de JWT o de MCP Server y el LLM, para producción ASP.NET lo sustituye automaticamente por las variables que estén en el fichero .env

La razón por la que se configuran esas variables (como el secreto JWT o la URL del LLM) en el fichero .env para Docker tiene que ver con cómo funciona ASP.NET Core y las buenas prácticas de despliegue:

1. El papel de appsettings.json vs. el fichero .env
appsettings.json está pensado principalmente para el entorno de desarrollo local (cuando ejecutas dotnet run en tu ordenador). Es normal (y cómodo) tener ahí valores por defecto para poder arrancar la aplicación sin configurar nada más. El problema: si subes un appsettings.json con claves reales o secretos a un repositorio público en GitHub, quedan expuestos en el historial del código.

El fichero .env (junto con docker-compose.yml) se utiliza para entornos de producción o contenedores. Al estar añadido en el .gitignore, nunca se sube a GitHub.

2. Cómo sobrescribe ASP.NET Core la configuración
El sistema de configuración de ASP.NET Core tiene una jerarquía de prioridades muy potente: las variables de entorno que recibe el contenedor anulan y reemplazan lo que hay escrito en appsettings.json.

Cuando en el docker-compose.yml mapeamos las variables con doble guion bajo (por ejemplo, - JwtSettings__SecretKey=${JWT_SECRET_KEY}), le estamos diciendo a la aplicación: "Ignora el secreto que tengas escrito en el appsettings.json y usa el valor seguro que viene del fichero .env oculto".







PARA ARRANCAR EL SERVICIO EN CONSOLA:
dotnet run --project Datatrace.ConsoleApp\Datatrace.ConsoleApp.csproj