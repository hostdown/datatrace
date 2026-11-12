using System.Net.Http.Headers;

namespace Datatrace.Client.Services
{
    public class TelemetryClientService
    {
        private readonly HttpClient _httpClient;

        public TelemetryClientService(string baseUrl)
        {
            _httpClient = new HttpClient
            {
                BaseAddress = new Uri(baseUrl)
            };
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
                using var content = new MultipartFormDataContent();
                await using var stream = File.OpenRead(filePath);
                var fileContent = new StreamContent(stream);
                
                fileContent.Headers.ContentType = new MediaTypeHeaderValue("text/csv");
                content.Add(fileContent, "file", Path.GetFileName(filePath));

                var response = await _httpClient.PostAsync("api/telemetry/upload-csv", content);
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
    }
}