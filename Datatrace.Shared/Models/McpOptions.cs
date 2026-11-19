namespace Datatrace.Shared.Models
{
    /// <summary>
    /// Mapea la sección McpSettings de appsettings.json o variables de entorno.
    /// </summary>
    public class McpOptions
    {
        // Valores soportados: "Hybrid" (Reglas primero, luego LLM), "RulesOnly", "LlmOnly"
        public string RoutingMode { get; set; } = "Hybrid";

        // URL del endpoint del LLM (ej. Google Gemini API)
        public string LlmApiUrl { get; set; } = "https://generativelanguage.googleapis.com/v1beta/models/gemini-1.5-flash:generateContent";

        // Modelo a utilizar
        public string LlmModel { get; set; } = "gemini-1.5-flash";

        // Clave de API para autenticarse en servicios externos como Google AI Studio
        public string LlmApiKey { get; set; } = string.Empty;
    }
}