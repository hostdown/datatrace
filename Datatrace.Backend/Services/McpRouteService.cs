using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Options;
using Datatrace.Shared.DTOs;
using Datatrace.Shared.Models;
using Datatrace.Shared.Repositories;

namespace Datatrace.Backend.Services
{
    /// <summary>
    /// Implementa el doble enrutador MCP (Reglas con LINQ primero, LLM como alternativa)
    /// siguiendo la configuración definida en appsettings.json.
    /// </summary>
    public class McpRouterService
    {
        private readonly IDataRepository _repository;
        private readonly McpOptions _mcpOptions;
        private readonly HttpClient _httpClient;

        public McpRouterService(
            IDataRepository repository,
            IOptions<McpOptions> mcpOptions,
            HttpClient httpClient)
        {
            _repository = repository;
            _mcpOptions = mcpOptions.Value;
            _httpClient = httpClient;
        }

        public async Task<McpQueryResponse> ProcessPromptAsync(string prompt)
        {
            if (string.IsNullOrWhiteSpace(prompt))
            {
                return new McpQueryResponse
                {
                    Success = false,
                    Error = "La consulta en lenguaje natural no puede estar vacía."
                };
            }

            // 1. Obtener los datos reales desde el repositorio activo (DataSet o EF Core)
            var allRecords = (await _repository.GetAllAsync()).ToList();

            if (allRecords.Count == 0)
            {
                return new McpQueryResponse
                {
                    Success = true,
                    RouterUsed = "System Check",
                    Summary = $"No hay registros cargados actualmente en el repositorio ({_repository.PersistenceModeName}). Importa primero un archivo CSV.",
                    Data = new List<HighMemoryTaskDto>()
                };
            }

            string mode = _mcpOptions.RoutingMode;

            // 2. FASE 1: Enrutador basado en reglas (si el modo es "Hybrid" o "RulesOnly")
            if (mode.Equals("Hybrid", StringComparison.OrdinalIgnoreCase) ||
                mode.Equals("RulesOnly", StringComparison.OrdinalIgnoreCase))
            {
                var ruleResult = TryResolveWithRules(prompt, allRecords);

                if (ruleResult != null)
                {
                    return ruleResult;
                }

                // Si estamos en modo estricto "RulesOnly" y no hubo coincidencia
                if (mode.Equals("RulesOnly", StringComparison.OrdinalIgnoreCase))
                {
                    return new McpQueryResponse
                    {
                        Success = true,
                        RouterUsed = "Rule-Based Router (Sin coincidencia)",
                        Summary = "Ninguna regla predefinida coincide con tu consulta y el enrutador LLM está desactivado en appsettings.json.",
                        Data = new List<HighMemoryTaskDto>()
                    };
                }
            }

            // 3. FASE 2: Enrutador basado en LLM (interviene cuando las reglas no coinciden o en modo "LlmOnly")
            return await ResolveWithLlmAsync(prompt, allRecords);
        }

        // =========================================================================
        // MOTOR 1: REGLAS MANUALES CON CONSULTAS LINQ SOBRE DATOS REALES
        // =========================================================================
        private McpQueryResponse? TryResolveWithRules(string prompt, List<TaskTelemetry> records)
        {
            string q = prompt.ToLowerInvariant();

            // REGLA 1: Problemas de memoria RAM / Out Of Memory (OOM / ExitCode 137)
            if (q.Contains("memoria") || q.Contains("ram") || q.Contains("oom") || q.Contains("137"))
            {
                var highRamTasks = records
                    .Where(t => t.RamUsagePct >= 85.0 || t.ExitCode == 137 || t.Status.Contains("OOM", StringComparison.OrdinalIgnoreCase))
                    .OrderByDescending(t => t.RamUsagePct)
                    .Select(t => new HighMemoryTaskDto
                    {
                        TaskId = t.TaskId,
                        ContainerImage = t.ContainerImage,
                        ClusterNode = t.ClusterNode,
                        RamUsagePct = t.RamUsagePct,
                        DurationMinutes = Math.Round(t.ExecutionTimeSeconds / 60.0, 2)
                    })
                    .ToList();

                if (highRamTasks.Count == 0)
                {
                    return new McpQueryResponse
                    {
                        Success = true,
                        RouterUsed = "Rule-Based Router (LINQ)",
                        Summary = "[Regla: Memoria/OOM] No se detectaron contenedores con consumo crítico de RAM (>=85%) ni fallos OOM.",
                        Data = new List<HighMemoryTaskDto>()
                    };
                }

                var details = string.Join("; ", highRamTasks.Select(t =>
                    $"{t.TaskId} ({t.ContainerImage} en {t.ClusterNode}: {t.RamUsagePct:F1}% RAM)"));

                return new McpQueryResponse
                {
                    Success = true,
                    RouterUsed = "Rule-Based Router (LINQ)",
                    Summary = $"[Regla: Memoria/OOM] Se encontraron {highRamTasks.Count} tareas con alerta de memoria: {details}.",
                    Data = highRamTasks
                };
            }

            // REGLA 2: Consumo de CPU / Pico de procesador
            if (q.Contains("cpu") || q.Contains("procesador") || q.Contains("carga"))
            {
                double avgCpu = records.Average(t => t.CpuUsagePct);
                var topCpu = records.OrderByDescending(t => t.CpuUsagePct).First();

                return new McpQueryResponse
                {
                    Success = true,
                    RouterUsed = "Rule-Based Router (LINQ)",
                    Summary = $"[Regla: Métricas CPU] El consumo medio de CPU en el clúster es del {avgCpu:F2}%. " +
                              $"La tarea con mayor carga es '{topCpu.TaskId}' ({topCpu.ContainerImage}) con un {topCpu.CpuUsagePct:F1}% en el nodo '{topCpu.ClusterNode}'.",
                    Data = new List<HighMemoryTaskDto>()
                };
            }

            // REGLA 3: Tareas fallidas o códigos de salida distintos de 0
            if (q.Contains("fallo") || q.Contains("error") || q.Contains("failed") || q.Contains("fallidas"))
            {
                var failedTasks = records
                    .Where(t => t.ExitCode != 0 || t.Status.Contains("Fail", StringComparison.OrdinalIgnoreCase))
                    .ToList();

                if (failedTasks.Count == 0)
                {
                    return new McpQueryResponse
                    {
                        Success = true,
                        RouterUsed = "Rule-Based Router (LINQ)",
                        Summary = "[Regla: Errores] Todas las tareas registradas finalizaron correctamente (ExitCode 0).",
                        Data = new List<HighMemoryTaskDto>()
                    };
                }

                var list = string.Join(", ", failedTasks.Select(t => $"{t.TaskId} (ExitCode: {t.ExitCode}, Estado: {t.Status})"));
                return new McpQueryResponse
                {
                    Success = true,
                    RouterUsed = "Rule-Based Router (LINQ)",
                    Summary = $"[Regla: Errores] Hay {failedTasks.Count} tareas con errores: {list}.",
                    Data = new List<HighMemoryTaskDto>()
                };
            }

            // REGLA 4: Tiempo de ejecución / Tareas más lentas
            if (q.Contains("tiempo") || q.Contains("lenta") || q.Contains("lentas") || q.Contains("duracion") || q.Contains("duración"))
            {
                double avgTime = records.Average(t => t.ExecutionTimeSeconds);
                var slowest = records.OrderByDescending(t => t.ExecutionTimeSeconds).First();

                return new McpQueryResponse
                {
                    Success = true,
                    RouterUsed = "Rule-Based Router (LINQ)",
                    Summary = $"[Regla: Tiempos de Ejecución] La duración media de ejecución es de {avgTime:F2}s. " +
                              $"La tarea más lenta fue '{slowest.TaskId}' ({slowest.ContainerImage}) con {slowest.ExecutionTimeSeconds:F1} segundos.",
                    Data = new List<HighMemoryTaskDto>()
                };
            }

            // REGLA 5: Resumen general / Conteo total / Nodos activos
            if (q.Contains("resumen") || q.Contains("total") || q.Contains("cuantas") || q.Contains("cuántas") || q.Contains("nodos"))
            {
                var nodes = records.Select(t => t.ClusterNode).Distinct().ToList();
                var namespaces = records.Select(t => t.Namespace).Distinct().ToList();

                return new McpQueryResponse
                {
                    Success = true,
                    RouterUsed = "Rule-Based Router (LINQ)",
                    Summary = $"[Regla: Resumen General] Total de registros en '{_repository.PersistenceModeName}': {records.Count}. " +
                              $"Nodos activos ({nodes.Count}): {string.Join(", ", nodes)}. " +
                              $"Namespaces ({namespaces.Count}): {string.Join(", ", namespaces)}.",
                    Data = new List<HighMemoryTaskDto>()
                };
            }

            // Si no coincide ninguna palabra clave, devolvemos null para activar el enrutador LLM
            return null;
        }

        // =========================================================================
        // MOTOR 2: ENRUTADOR LLM (INTERVIENE CUANDO NINGUNA REGLA COINCIDE)
        // =========================================================================
        private async Task<McpQueryResponse> ResolveWithLlmAsync(string prompt, List<TaskTelemetry> records)
        {
            var contextSnapshot = records.Take(15).Select(t => new
            {
                t.TaskId,
                t.ClusterNode,
                t.Namespace,
                t.ContainerImage,
                t.CpuUsagePct,
                t.RamUsagePct,
                t.ExecutionTimeSeconds,
                t.Status,
                t.ExitCode
            });

            string jsonContext = JsonSerializer.Serialize(contextSnapshot);
            string fullPrompt =
                $"Eres un asistente experto en telemetría de clústeres. Responde en español de forma breve y precisa basándote únicamente en estos datos JSON:\n" +
                $"{jsonContext}\n\nPregunta del usuario: {prompt}";

            try
            {
                using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
                
                // Estructura de payload compatible con la API de Google Gemini
                var payload = new
                {
                    contents = new[]
                    {
                        new
                        {
                            parts = new[]
                            {
                                new { text = fullPrompt }
                            }
                        }
                    }
                };

                // Construir la URL añadiendo la clave de API como parámetro ?key=...
                string apiUrl = $"{_mcpOptions.LlmApiUrl}?key={_mcpOptions.LlmApiKey}";

                var response = await _httpClient.PostAsJsonAsync(apiUrl, payload, cts.Token);

                if (response.IsSuccessStatusCode)
                {
                    var jsonDoc = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: cts.Token);
                    
                    // Extraer el texto de la respuesta estructurada de Gemini: candidates[0].content.parts[0].text
                    if (jsonDoc.TryGetProperty("candidates", out var candidates) && candidates.GetArrayLength() > 0)
                    {
                        var firstCandidate = candidates[0];
                        if (firstCandidate.TryGetProperty("content", out var content) &&
                            content.TryGetProperty("parts", out var parts) &&
                            parts.GetArrayLength() > 0)
                        {
                            string geminiAnswer = parts[0].GetProperty("text").GetString() ?? string.Empty;

                            return new McpQueryResponse
                            {
                                Success = true,
                                RouterUsed = $"Gemini AI ({_mcpOptions.LlmModel})",
                                Summary = geminiAnswer.Trim(),
                                Data = new List<HighMemoryTaskDto>()
                            };
                        }
                    }
                }
            }
            catch
            {
                // Si hay un fallo de red o la API key no es válida, se activa el respaldo analítico
            }

            // Respaldo analítico si falla la conexión con Gemini
            double avgCpu = records.Average(r => r.CpuUsagePct);
            double avgRam = records.Average(r => r.RamUsagePct);
            int totalErrors = records.Count(r => r.ExitCode != 0);

            return new McpQueryResponse
            {
                Success = true,
                RouterUsed = "LLM Fallback (Sin conexión a Gemini)",
                Summary = $"[Fallback] La consulta \"{prompt}\" no coincidió con reglas fijas. Análisis sobre {records.Count} registros: CPU media {avgCpu:F1}%, RAM media {avgRam:F1}%, incidencias: {totalErrors}.",
                Data = new List<HighMemoryTaskDto>()
            };
        }
    }
}