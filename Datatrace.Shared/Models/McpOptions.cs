namespace Datatrace.Shared.Models
{
    /// <summary>
    /// Mapea la sección McpSettings de appsettings.json (Patrón Options).
    /// </summary>
    public class McpOptions
    {
        // Valores soportados: "Hybrid" (Reglas primero, luego LLM), "RulesOnly", "LlmOnly"
        public string RoutingMode { get; set; } = "Hybrid";

        // Configuración opcional para conectar con un LLM real (ej. Ollama local o API compatible con OpenAI)
        public string LlmApiUrl { get; set; } = "http://localhost:11434/api/generate";
        public string LlmModel { get; set; } = "llama3";
        public string LlmApiKey { get; set; } = string.Empty;
    }
}