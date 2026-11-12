using Datatrace.Client.Services;

Console.WriteLine("============================================");
Console.WriteLine("   PRUEBA DE CLIENTE Y SERVIDOR MCP        ");
Console.WriteLine("============================================");

// Dirección donde se ejecutará nuestro Backend
string backendUrl = "http://localhost:5000";

// Creamos la instancia de nuestro cliente MCP
var mcpClient = new McpClientService(backendUrl);

// Enviamos una pregunta en lenguaje natural
string prompt = "Dime qué contenedores tienen problemas de memoria RAM";
Console.WriteLine($"\nEnviando consulta: \"{prompt}\"...\n");

var response = await mcpClient.AskNaturalLanguageQuestionAsync(prompt);

if (response != null && response.Success)
{
    Console.WriteLine($"[RESPUESTA DEL SERVIDOR MCP]:");
    Console.WriteLine($"-> {response.Summary}\n");
}
else
{
    Console.WriteLine($"[ERROR]: {response?.Error ?? "No se recibió respuesta."}");
}