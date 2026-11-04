using System.Net.Http.Json;
using Datatrace.Shared.DTOs;

namespace Datatrace.Client.Services
{
    public class McpClientService
    {
        private readonly HttpClient _httpClient;

        public McpClientService(string baseUrl)
        {
            _httpClient = new HttpClient
            {
                BaseAddress = new Uri(baseUrl)
            };
        }

        public async Task<McpQueryResponse?> AskNaturalLanguageQuestionAsync(string prompt)
        {
            try
            {
                var request = new McpQueryRequest { Prompt = prompt };

                HttpResponseMessage httpResponse = await _httpClient.PostAsJsonAsync("api/mcp/query", request);

                if (httpResponse.IsSuccessStatusCode)
                {
                    return await httpResponse.Content.ReadFromJsonAsync<McpQueryResponse>();
                }

                return new McpQueryResponse
                {
                    Success = false,
                    Error = $"Error del servidor HTTP: {httpResponse.StatusCode}"
                };
            }
            catch (Exception ex)
            {
                return new McpQueryResponse
                {
                    Success = false,
                    Error = $"No se pudo conectar con el servidor Backend: {ex.Message}"
                };
            }
        }
    }
}