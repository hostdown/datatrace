namespace Datatrace.Shared.Models
{
    public class TaskTelemetry
    {
        public int Id { get; set; }

        public string TaskId { get; set; } = string.Empty;

        public string ClusterNode { get; set; } = string.Empty;

        public string Namespace { get; set; } = string.Empty;

        public string ContainerImage { get; set; } = string.Empty;

        public DateTime Timestamp { get; set; }

        public double ExecutionTimeSeconds { get; set; }

        public double CpuLimitVCpu { get; set; }

        public double CpuUsagePct { get; set; }

        public double RamLimitMb { get; set; }

        public double RamUsageMb { get; set; }

        public double RamUsagePct { get; set; }

        public string Status { get; set; } = string.Empty;

        public int ExitCode { get; set; }
    }
}