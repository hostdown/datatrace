using Microsoft.AspNetCore.Mvc;
using Datatrace.Shared.DTOs;

namespace Datatrace.Backend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class McpController : ControllerBase
    {
        private readonly List<HighMemoryTaskDto> _telemetryData = new()
        {
            new HighMemoryTaskDto { TaskId = "task-101", ContainerImage = "redis:7-alpine", ClusterNode = "node-eu-01", RamUsagePct = 94.5, DurationMinutes = 18.0 },
            new HighMemoryTaskDto { TaskId = "task-102", ContainerImage = "postgres:15", ClusterNode = "node-eu-02", RamUsagePct = 91.2, DurationMinutes = 12.5 },
            new HighMemoryTaskDto { TaskId = "task-103", ContainerImage = "nginx:latest", ClusterNode = "node-eu-01", RamUsagePct = 42.0, DurationMinutes = 120.0 }
        };

        [HttpPost("query")]
        public ActionResult<McpQueryResponse> ExecuteQuery([FromBody] McpQueryRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.Prompt))
            {
                return BadRequest(new McpQueryResponse { Success = false, Error = "El texto de la consulta está vacío." });
            }

            string text = request.Prompt.ToLower();

            if (text.Contains("memoria") || text.Contains("ram"))
            {
                var filteredResults = _telemetryData
                    .Where(t => t.RamUsagePct > 90.0 && t.DurationMinutes > 10.0)
                    .OrderByDescending(t => t.RamUsagePct)
                    .ToList();

                return Ok(new McpQueryResponse
                {
                    Success = true,
                    Summary = $"Se han encontrado {filteredResults.Count} contenedores consumiendo más del 90% de RAM.",
                    Data = filteredResults
                });
            }

            return Ok(new McpQueryResponse
            {
                Success = false,
                Error = "No se reconoció la intención. Prueba a preguntar por consumo de memoria o RAM."
            });
        }
    }
}