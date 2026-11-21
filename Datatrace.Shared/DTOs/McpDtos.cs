namespace Datatrace.Shared.DTOs
{
    public class McpQueryRequest
    {
        public string Prompt { get; set; } = string.Empty;
        public string? RoutingMode { get; set; }
    }

    public class McpQueryResponse
    {
        public bool Success { get; set; }
        public string Summary { get; set; } = string.Empty;
        public string RouterUsed { get; set; } = string.Empty;
        public List<HighMemoryTaskDto>? Data { get; set; }
        public string? Error { get; set; }
    }

    public class HighMemoryTaskDto
    {
        public string TaskId { get; set; } = string.Empty;
        public string ContainerImage { get; set; } = string.Empty;
        public string ClusterNode { get; set; } = string.Empty;
        public double RamUsagePct { get; set; }
        public double DurationMinutes { get; set; }
    }
    
}