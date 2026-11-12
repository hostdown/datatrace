namespace Datatrace.Shared.Models
{
    /// <summary>
    /// Representa un registro de telemetría de una tarea o contenedor en el clúster.
    /// </summary>
    public class TaskTelemetry
    {
        // Clave primaria para la base de datos (Entity Framework)
        public int Id { get; set; }

        // Identificador único de la tarea asignado por el orquestador (ej: "task-000123")
        public string TaskId { get; set; } = string.Empty;

        // Nombre del servidor o nodo físico/virtual donde se ejecutó (ej: "node-aws-euwest1-01")
        public string ClusterNode { get; set; } = string.Empty;

        // Entorno o espacio de nombres en el clúster (ej: "production", "staging")
        public string Namespace { get; set; } = string.Empty;

        // Imagen del contenedor Docker ejecutada (ej: "redis:7-alpine", "nginx:latest")
        public string ContainerImage { get; set; } = string.Empty;

        // Fecha y hora exacta en la que se registró la métrica
        public DateTime Timestamp { get; set; }

        // Tiempo total que tardó la tarea en ejecutarse (en segundos)
        public double ExecutionTimeSeconds { get; set; }

        // Cantidad máxima de vCPUs asignadas a la tarea (ej: 0.5, 1.0, 2.0)
        public double CpuLimitVCpu { get; set; }

        // Porcentaje de CPU consumido por la tarea respecto a su límite (0.0% a 100.0%)
        public double CpuUsagePct { get; set; }

        // Límite de memoria RAM asignada en Megabytes (ej: 512, 1024, 2048)
        public double RamLimitMb { get; set; }

        // Consumo real de memoria RAM en Megabytes
        public double RamUsageMb { get; set; }

        // Porcentaje de memoria RAM consumida respecto al límite (0.0% a 100.0%)
        public double RamUsagePct { get; set; }

        // Estado final de la ejecución (ej: "Finished", "Failed_OOM", "Evicted")
        public string Status { get; set; } = string.Empty;

        // Código de salida del proceso (0 para ejecución exitosa, 137 para Out Of Memory)
        public int ExitCode { get; set; }
    }
}