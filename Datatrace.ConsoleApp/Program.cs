using Microsoft.Extensions.Configuration;
using Datatrace.Client.Services;

// 1. Cargar la configuración centralizada desde appsettings.json
var config = new ConfigurationBuilder()
    .SetBasePath(AppContext.BaseDirectory)
    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
    .Build();

string backendUrl = config["BackendSettings:BaseUrl"] ?? "http://localhost:5000";
string persistenceMode = config["PersistenceSettings:DefaultMode"] ?? "Disconnected";

// 2. Instanciar los servicios de cliente
var telemetryService = new TelemetryClientService(backendUrl);
var mcpService = new McpClientService(backendUrl);

bool exit = false;

while (!exit)
{
    Console.Clear();
    Console.WriteLine("=================================================");
    Console.WriteLine("        DATATRACE - CONSOLA DE ADMINISTRACIÓN    ");
    Console.WriteLine("=================================================");
    Console.WriteLine($"-> Backend URL: {backendUrl}");
    Console.WriteLine($"-> Persistencia en JSON: {persistenceMode}");
    Console.WriteLine("-------------------------------------------------");
    Console.WriteLine("1. Importar archivo CSV de Kaggle al Backend");
    Console.WriteLine("2. Enviar consulta en lenguaje natural (MCP)");
    Console.WriteLine("0. Salir");
    Console.WriteLine("-------------------------------------------------");
    Console.Write("Seleccione una opción: ");

    string? option = Console.ReadLine();

    switch (option)
    {
        case "1":
            await HandleCsvUpload(telemetryService);
            break;
        case "2":
            await HandleMcpQuery(mcpService);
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
    Console.Write("Escriba su consulta: ");
    string? prompt = Console.ReadLine();

    if (string.IsNullOrWhiteSpace(prompt))
    {
        prompt = "Dime qué contenedores tienen problemas de memoria RAM";
    }

    Console.WriteLine($"\n[ENVIANDO PROMPT]: \"{prompt}\"...\n");
    var response = await mcpService.AskNaturalLanguageQuestionAsync(prompt);

    if (response != null && response.Success)
    {
        Console.WriteLine("[RESPUESTA MCP]:");
        Console.WriteLine($"-> {response.Summary}\n");
    }
    else
    {
        Console.WriteLine($"[ERROR]: {response?.Error ?? "No se recibió respuesta."}");
    }

    Console.WriteLine("Pulse cualquier tecla para volver al menú principal...");
    Console.ReadKey();
}