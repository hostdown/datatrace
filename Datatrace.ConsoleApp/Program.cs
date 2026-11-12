using Microsoft.Extensions.Configuration;
using Datatrace.Client.Services;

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
    Console.WriteLine("4. Cerrar sesión");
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
    Console.Write("Usuario (Intro para 'admin'): ");
    string? username = Console.ReadLine();
    if (string.IsNullOrWhiteSpace(username)) username = "admin";

    Console.Write("Contraseña (Intro para 'admin123'): ");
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
    Console.WriteLine("\n--- CONSULTA MCP (LENGUAJE NATURAL) ---");
    Console.WriteLine("Ejemplos: 'problemas de memoria ram', 'consumo de cpu', 'tareas con fallo', 'resumen general'");
    Console.Write("\nEscriba su consulta: ");
    string? prompt = Console.ReadLine();

    if (string.IsNullOrWhiteSpace(prompt))
    {
        prompt = "Dime qué contenedores tienen problemas de memoria RAM";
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
                Console.WriteLine($"  - {task.TaskId} | Imagen: {task.ContainerImage} | Nodo: {task.ClusterNode} | RAM: {task.RamUsagePct:F1}% | Duración: {task.DurationMinutes} min");
            }
            Console.WriteLine();
        }
    }
    else
    {
        Console.WriteLine($"[ERROR]: {response.Error ?? "No se recibió respuesta válida."}");
    }

    Console.WriteLine("Pulse cualquier tecla para volver al menú principal...");
    Console.ReadKey();
}