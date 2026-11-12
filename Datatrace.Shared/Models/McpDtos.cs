namespace Datatrace.Shared.Models
{
    public class McpRequest
    {
        public string Prompt { get; set; } = string.Empty;
    }

    public class McpResponse
    {
        public bool Success { get; set; }
        public string Summary { get; set; } = string.Empty;
        public string RouterUsed { get; set; } = string.Empty;
        public string? Error { get; set; }
    }
}