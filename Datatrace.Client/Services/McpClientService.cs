using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Datatrace.Shared.DTOs;

namespace Datatrace.Client.Services
{
    public class McpClientService
    {
        private readonly HttpClient _httpClient;
        private readonly AuthClientService _authService;

        public McpClientService(string baseUrl, AuthClientService authService)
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

        public async Task<McpQueryResponse> AskNaturalLanguageQuestionAsync(string prompt)
        {
            try
            {
                AttachAuthorizationHeader();

                var request = new McpQueryRequest { Prompt = prompt };
                var response = await _httpClient.PostAsJsonAsync("api/mcp/query", request);

                if (response.StatusCode == HttpStatusCode.Unauthorized)
                {
                    return new McpQueryResponse
                    {
                        Success = false,
                        Error = "Acceso denegado (401 Unauthorized). Inicia sesión primero para consultar el servidor MCP."
                    };
                }

                if (response.IsSuccessStatusCode)
                {
                    var result = await response.Content.ReadFromJsonAsync<McpQueryResponse>();
                    return result ?? new McpQueryResponse
                    {
                        Success = false,
                        Error = "La respuesta del servidor MCP llegó vacía."
                    };
                }

                string errorBody = await response.Content.ReadAsStringAsync();
                return new McpQueryResponse
                {
                    Success = false,
                    Error = $"Error HTTP {(int)response.StatusCode}: {errorBody}"
                };
            }
            catch (Exception ex)
            {
                return new McpQueryResponse
                {
                    Success = false,
                    Error = $"Error de conexión con el servidor MCP: {ex.Message}"
                };
            }
        }
    }
}