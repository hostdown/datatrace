using Microsoft.Extensions.Configuration;
using Datatrace.Client.Services;
using Datatrace.Shared.Models;

// 1. Cargar configuración desde AppContext.BaseDirectory
var config = new ConfigurationBuilder()
    .SetBasePath(AppContext.BaseDirectory)
    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
    .Build();

string backendUrl = config["BackendSettings:BaseUrl"] ?? "http://localhost:5000";
string persistenceMode = config["PersistenceSettings:DefaultMode"] ?? "Disconnected";

// 2. Instanciar servicios compartiendo la sesión JWT
var authService = new AuthClientService(backendUrl);
var telemetryService = new TelemetryClientService(backendUrl, authService);
var mcpService = new McpClientService(backendUrl, authService);

bool exit = false;

while (!exit)
{
    Console.Clear();
    Console.WriteLine("=================================================");
    Console.WriteLine("        DATATRACE - CONSOLA DE ADMINISTRACIÓN    ");
    Console.WriteLine("=================================================");
    Console.WriteLine($"-> Backend URL: {backendUrl}");
    Console.WriteLine($"-> Persistencia cliente: {persistenceMode}");

    if (authService.IsAuthenticated)
    {
        Console.WriteLine($"-> Sesión JWT: ACTIVA (Usuario: {authService.CurrentUser} | Expira: {authService.TokenExpiration:HH:mm:ss} UTC)");
    }
    else
    {
        Console.WriteLine("-> Sesión JWT: NO AUTENTICADO (Endpoints protegidos)");
    }

    Console.WriteLine("-------------------------------------------------");
    Console.WriteLine("1. Iniciar sesión (Obtener Token JWT)");
    Console.WriteLine("2. Importar archivo CSV al Backend");
    Console.WriteLine("3. Enviar consulta en lenguaje natural (MCP)");
    Console.WriteLine("4. Listar registros de telemetría (Read)");
    Console.WriteLine("5. Crear nuevo registro de telemetría (Create)");
    Console.WriteLine("6. Actualizar registro existente (Update)");
    Console.WriteLine("7. Eliminar registro por ID (Delete)");
    Console.WriteLine("8. Cerrar sesión");
    Console.WriteLine("0. Salir");
    Console.WriteLine("-------------------------------------------------");
    Console.Write("Seleccione una opción: ");

    string? option = Console.ReadLine();

    switch (option)
    {
        case "1":
            await HandleLogin(authService);
            break;
        case "2":
            await HandleCsvUpload(telemetryService);
            break;
        case "3":
            await HandleMcpQuery(mcpService);
            break;
        case "4":
            await HandleListTelemetry(telemetryService);
            break;
        case "5":
            await HandleCreateTelemetry(telemetryService);
            break;
        case "6":
            await HandleUpdateTelemetry(telemetryService);
            break;
        case "7":
            await HandleDeleteTelemetry(telemetryService);
            break;
        case "8":
            authService.Logout();
            Console.WriteLine("\n[INFO] Sesión cerrada. Token JWT eliminado de memoria.");
            Console.WriteLine("Pulse cualquier tecla para continuar...");
            Console.ReadKey();
            break;
        case "0":
            exit = true;
            break;
        default:
            Console.WriteLine("\n[!] Opción no válida. Pulse cualquier tecla para reintentar.");
            Console.ReadKey();
            break;
    }
}

// =========================================================================
// MÉTODOS AUXILIARES DEL MENÚ
// =========================================================================

static async Task HandleLogin(AuthClientService authService)
{
    Console.WriteLine("\n--- INICIO DE SESIÓN (JWT) ---");
    Console.Write("Usuario: ");
    string? username = Console.ReadLine();
    if (string.IsNullOrWhiteSpace(username)) username = "admin";

    Console.Write("Contraseña: ");
    string? password = Console.ReadLine();
    if (string.IsNullOrWhiteSpace(password)) password = "admin123";

    Console.WriteLine("\n[INFO] Autenticando contra /api/login...");
    var (success, message) = await authService.LoginAsync(username.Trim(), password.Trim());

    if (success)
    {
        Console.WriteLine($"\n[ÉXITO] {message}");
        Console.WriteLine($"Token recibido: {authService.Token?[..Math.Min(35, authService.Token.Length)]}...");
    }
    else
    {
        Console.WriteLine($"\n[ERROR] {message}");
    }

    Console.WriteLine("\nPulse cualquier tecla para volver al menú principal...");
    Console.ReadKey();
}

static async Task HandleCsvUpload(TelemetryClientService service)
{
    Console.WriteLine("\n--- IMPORTACIÓN DE DATASET DE TELEMETRÍA ---");
    Console.Write("Ingrese la ruta del archivo CSV (Intro para 'telemetry_sample.csv'): ");
    string? inputPath = Console.ReadLine();

    string filePath = string.IsNullOrWhiteSpace(inputPath) ? "telemetry_sample.csv" : inputPath.Trim();

    Console.WriteLine($"\n[INFO] Subiendo '{filePath}' al servidor...");
    var (success, responseMessage) = await service.UploadCsvAsync(filePath);

    if (success)
    {
        Console.WriteLine("\n[ÉXITO] Respuesta del servidor:");
        Console.WriteLine(responseMessage);
    }
    else
    {
        Console.WriteLine("\n[ERROR]:");
        Console.WriteLine(responseMessage);
    }

    Console.WriteLine("\nPulse cualquier tecla para volver al menú principal...");
    Console.ReadKey();
}

static async Task HandleMcpQuery(McpClientService mcpService)
{
    Console.Clear();
    Console.WriteLine("=================================================");
    Console.WriteLine("        CONSULTA MCP (LENGUAJE NATURAL / LLM)    ");
    Console.WriteLine("=================================================");
    Console.WriteLine("Escribe tu pregunta o escribe '0' para volver al menú.");
    Console.WriteLine("Ejemplos: 'problemas de memoria ram', 'consumo de cpu', 'dime el numero de contenedores'");
    Console.WriteLine("-------------------------------------------------");

    bool exitMcpSession = false;

    while (!exitMcpSession)
    {
        Console.Write("\nEscriba su consulta (o '0' para volver): ");
        string? prompt = Console.ReadLine();

        // Si escribe '0' o deja vacío, salimos al menú principal
        if (string.IsNullOrWhiteSpace(prompt) || prompt.Trim() == "0")
        {
            exitMcpSession = true;
            break;
        }

        Console.WriteLine($"\n[ENVIANDO PROMPT]: \"{prompt}\"...\n");
        var response = await mcpService.AskNaturalLanguageQuestionAsync(prompt);

        if (response.Success)
        {
            Console.WriteLine($"[ENRUTADOR USADO]: {response.RouterUsed}");
            Console.WriteLine("[RESPUESTA MCP]:");
            Console.WriteLine($"-> {response.Summary}\n");

            if (response.Data != null && response.Data.Count > 0)
            {
                Console.WriteLine("Detalle de contenedores detectados:");
                foreach (var task in response.Data)
                {
                    Console.WriteLine($"  - {task.TaskId} | Imagen: {task.ContainerImage} | Nodo: {task.ClusterNode} | RAM: {task.RamUsagePct:F1}% | Estado: {task.DurationMinutes} min");
                }
                Console.WriteLine();
            }
        }
        else
        {
            Console.WriteLine($"[ERROR]: {response.Error ?? "No se recibió respuesta válida."}");
        }

        Console.WriteLine("-------------------------------------------------");
    }
}

static async Task HandleListTelemetry(TelemetryClientService telemetryService)
{
    Console.Clear();
    Console.WriteLine("=================================================");
    Console.WriteLine("        LISTA DE REGISTROS DE TELEMETRÍA         ");
    Console.WriteLine("=================================================");
    
    var (success, response) = await telemetryService.GetAllTelemetryAsync();
    if (success)
    {
        Console.WriteLine(response);
    }
    else
    {
        Console.WriteLine($"[ERROR]: {response}");
    }
    
    Console.WriteLine("\n-------------------------------------------------");
    Console.Write("Pulse cualquier tecla para volver al menú...");
    Console.ReadKey();
}

static async Task HandleCreateTelemetry(TelemetryClientService telemetryService)
{
    Console.Clear();
    Console.WriteLine("=================================================");
    Console.WriteLine("        CREAR NUEVO REGISTRO DE TELEMETRÍA       ");
    Console.WriteLine("=================================================");

    var task = new TaskTelemetry();

    Console.Write("Task ID (ej. task-999): ");
    task.TaskId = Console.ReadLine() ?? "task-999";

    Console.Write("Cluster Node (ej. node-eu-01): ");
    task.ClusterNode = Console.ReadLine() ?? "node-eu-01";

    Console.Write("Namespace (ej. default): ");
    task.Namespace = Console.ReadLine() ?? "default";

    Console.Write("Container Image (ej. nginx:latest): ");
    task.ContainerImage = Console.ReadLine() ?? "nginx:latest";

    Console.Write("CPU Usage Pct (ej. 45.5): ");
    if (double.TryParse(Console.ReadLine(), out double cpu)) task.CpuUsagePct = cpu;

    Console.Write("RAM Usage Pct (ej. 60.0): ");
    if (double.TryParse(Console.ReadLine(), out double ram)) task.RamUsagePct = ram;

    Console.Write("Execution Time Seconds (ej. 120): ");
    if (double.TryParse(Console.ReadLine(), out double execTime)) task.ExecutionTimeSeconds = execTime;

    Console.Write("Status (ej. Running / Completed / Failed): ");
    task.Status = Console.ReadLine() ?? "Running";

    Console.Write("Exit Code (0 para éxito): ");
    if (int.TryParse(Console.ReadLine(), out int exitCode)) task.ExitCode = exitCode;

    var (success, response) = await telemetryService.CreateTelemetryAsync(task);
    if (success)
    {
        Console.WriteLine($"\n[ÉXITO]: {response}");
    }
    else
    {
        Console.WriteLine($"\n[ERROR]: {response}");
    }

    Console.WriteLine("\n-------------------------------------------------");
    Console.Write("Pulse cualquier tecla para volver al menú...");
    Console.ReadKey();
}

static async Task HandleUpdateTelemetry(TelemetryClientService telemetryService)
{
    Console.Clear();
    Console.WriteLine("=================================================");
    Console.WriteLine("        ACTUALIZAR REGISTRO DE TELEMETRÍA        ");
    Console.WriteLine("=================================================");
    
    Console.Write("Introduzca el ID numérico del registro a actualizar: ");
    if (!int.TryParse(Console.ReadLine(), out int id))
    {
        Console.WriteLine("ID inválido.");
        Console.ReadKey();
        return;
    }

    var task = new TaskTelemetry();
    task.Id = id;

    Console.Write("Nuevo Task ID: ");
    task.TaskId = Console.ReadLine() ?? "task-updated";

    Console.Write("Nuevo Cluster Node: ");
    task.ClusterNode = Console.ReadLine() ?? "node-eu-01";

    Console.Write("Nuevo Namespace: ");
    task.Namespace = Console.ReadLine() ?? "default";

    Console.Write("Nueva Container Image: ");
    task.ContainerImage = Console.ReadLine() ?? "nginx:latest";

    Console.Write("Nuevo CPU Usage Pct: ");
    if (double.TryParse(Console.ReadLine(), out double cpu)) task.CpuUsagePct = cpu;

    Console.Write("Nuevo RAM Usage Pct: ");
    if (double.TryParse(Console.ReadLine(), out double ram)) task.RamUsagePct = ram;

    Console.Write("Nuevo Execution Time Seconds: ");
    if (double.TryParse(Console.ReadLine(), out double execTime)) task.ExecutionTimeSeconds = execTime;

    Console.Write("Nuevo Status: ");
    task.Status = Console.ReadLine() ?? "Running";

    Console.Write("Nuevo Exit Code: ");
    if (int.TryParse(Console.ReadLine(), out int exitCode)) task.ExitCode = exitCode;

    var (success, response) = await telemetryService.UpdateTelemetryAsync(id, task);
    if (success)
    {
        Console.WriteLine($"\n[ÉXITO]: {response}");
    }
    else
    {
        Console.WriteLine($"\n[ERROR]: {response}");
    }

    Console.WriteLine("\n-------------------------------------------------");
    Console.Write("Pulse cualquier tecla para volver al menú...");
    Console.ReadKey();
}

static async Task HandleDeleteTelemetry(TelemetryClientService telemetryService)
{
    Console.Clear();
    Console.WriteLine("=================================================");
    Console.WriteLine("        ELIMINAR REGISTRO DE TELEMETRÍA          ");
    Console.WriteLine("=================================================");
    
    Console.Write("Introduzca el ID numérico del registro a eliminar: ");
    if (!int.TryParse(Console.ReadLine(), out int id))
    {
        Console.WriteLine("ID inválido.");
        Console.ReadKey();
        return;
    }

    var (success, response) = await telemetryService.DeleteTelemetryAsync(id);
    if (success)
    {
        Console.WriteLine($"\n[ÉXITO]: {response}");
    }
    else
    {
        Console.WriteLine($"\n[ERROR]: {response}");
    }

    Console.WriteLine("\n-------------------------------------------------");
    Console.Write("Pulse cualquier tecla para volver al menú...");
    Console.ReadKey();
}
