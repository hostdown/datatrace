using System;
using System.Net;
using System.Net.Http.Headers;
using Datatrace.Shared.Models;
using System.Net.Http.Json;

namespace Datatrace.Client.Services
{
    public class TelemetryClientService
    {
        private readonly HttpClient _httpClient;
        private readonly AuthClientService _authService;
        public TelemetryClientService(string baseUrl, AuthClientService authService)
        {
            _authService = authService;
            _httpClient = new HttpClient
            {
                BaseAddress = new Uri(baseUrl)
            };
        }
        private void AttachAuthorizationHeader()
        {
            if (_authService.IsAuthenticated)
            {
                _httpClient.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", _authService.Token);
            }
            else
            {
                _httpClient.DefaultRequestHeaders.Authorization = null;
            }
        }

        /// <summary>
        /// Envía un archivo CSV local al endpoint /api/telemetry/upload-csv del Backend.
        /// </summary>
        public async Task<(bool Success, string Message)> UploadCsvAsync(string filePath)
        {
            if (!File.Exists(filePath))
            {
                return (false, $"El archivo no existe en la ruta especificada: {filePath}");
            }

            try
            {
                AttachAuthorizationHeader();
                using var content = new MultipartFormDataContent();
                await using var stream = File.OpenRead(filePath);
                var fileContent = new StreamContent(stream);
                
                fileContent.Headers.ContentType = new MediaTypeHeaderValue("text/csv");
                content.Add(fileContent, "file", Path.GetFileName(filePath));

                var response = await _httpClient.PostAsync("api/telemetry/upload-csv", content);
                if (response.StatusCode == HttpStatusCode.Unauthorized)
                {
                    return (false, "Acceso denegado (401 Unauthorized). Debes iniciar sesión primero para obtener un Token JWT.");
                }
                
                string responseBody = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    return (true, responseBody);
                }

                return (false, $"Error HTTP {(int)response.StatusCode}: {responseBody}");
            }
            catch (Exception ex)
            {
                return (false, $"Excepción al conectar con la API: {ex.Message}");
            }
        }

        public async Task<(bool Success, string Response)> GetAllTelemetryAsync()
        {
            AttachAuthorizationHeader();
            var response = await _httpClient.GetAsync("api/telemetry");
            string content = await response.Content.ReadAsStringAsync();
            return (response.IsSuccessStatusCode, content);
        }

        // NUEVO MÉTODO PARA OBTENER LA LISTA DIRECTA Y PINTAR LA TABLA EN CONSOLA
        public async Task<(bool Success, List<TaskTelemetry>? Data, string Message)> GetAllTelemetryListAsync()
        {
            try
            {
                AttachAuthorizationHeader();
                var response = await _httpClient.GetAsync("api/telemetry");
                string content = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    return (false, null, $"Error HTTP {(int)response.StatusCode}: {content}");
                }

                // Analizar el JSON de forma flexible para evitar errores de deserialización
                using var doc = System.Text.Json.JsonDocument.Parse(content);
                var root = doc.RootElement;

                List<TaskTelemetry>? list = null;

                if (root.ValueKind == System.Text.Json.JsonValueKind.Array)
                {
                    // Si es directamente un array [ {...}, {...} ]
                    list = System.Text.Json.JsonSerializer.Deserialize<List<TaskTelemetry>>(content);
                }
                else if (root.ValueKind == System.Text.Json.JsonValueKind.Object)
                {
                    // Si viene envuelto en un objeto, buscamos dentro alguna propiedad que sea un array
                    foreach (var prop in root.EnumerateObject())
                    {
                        if (prop.Value.ValueKind == System.Text.Json.JsonValueKind.Array)
                        {
                            list = System.Text.Json.JsonSerializer.Deserialize<List<TaskTelemetry>>(prop.Value.GetRawText());
                            break;
                        }
                    }
                }

                if (list != null)
                {
                    return (true, list, "Registros obtenidos con éxito.");
                }
                else
                {
                    return (false, null, "El JSON recibido no contiene una lista válida de telemetría.");
                }
            }
            catch (Exception ex)
            {
                return (false, null, $"Excepción al procesar datos: {ex.Message}");
            }
        }

        public async Task<(bool Success, string Response)> CreateTelemetryAsync(TaskTelemetry record)
        {
            AttachAuthorizationHeader();
            var response = await _httpClient.PostAsJsonAsync("api/telemetry", record);
            string content = await response.Content.ReadAsStringAsync();
            return (response.IsSuccessStatusCode, content);
        }

        public async Task<(bool Success, string Response)> UpdateTelemetryAsync(int id, TaskTelemetry record)
        {
            AttachAuthorizationHeader();
            var response = await _httpClient.PutAsJsonAsync($"api/telemetry/{id}", record);
            string content = await response.Content.ReadAsStringAsync();
            return (response.IsSuccessStatusCode, content);
        }

        public async Task<(bool Success, string Response)> DeleteTelemetryAsync(int id)
        {
            AttachAuthorizationHeader();
            var response = await _httpClient.DeleteAsync($"api/telemetry/{id}");
            string content = await response.Content.ReadAsStringAsync();
            return (response.IsSuccessStatusCode, content);
        }
    }
}