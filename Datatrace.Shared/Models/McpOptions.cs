namespace Datatrace.Shared.Models
{
    public class McpOptions
    {
        public string RoutingMode { get; set; } = "Hybrid";
        public string LlmApiUrl { get; set; } = "https://generativelanguage.googleapis.com/v1beta/models/gemini-1.5-flash:generateContent";
        public string LlmModel { get; set; } = "gemini-1.5-flash";
        public string LlmApiKey { get; set; } = string.Empty;
    }
}