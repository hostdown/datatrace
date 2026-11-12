using System.Net.Http.Json;
using Datatrace.Shared.Models;

namespace Datatrace.Client.Services
{
    /// <summary>
    /// Gestiona la autenticación contra el Backend y mantiene el Token JWT en sesión.
    /// </summary>
    public class AuthClientService
    {
        private readonly HttpClient _httpClient;

        public string? Token { get; private set; }
        public string? CurrentUser { get; private set; }
        public DateTime? TokenExpiration { get; private set; }

        public bool IsAuthenticated =>
            !string.IsNullOrWhiteSpace(Token) &&
            (!TokenExpiration.HasValue || TokenExpiration.Value > DateTime.UtcNow);

        public AuthClientService(string baseUrl)
        {
            _httpClient = new HttpClient
            {
                BaseAddress = new Uri(baseUrl)
            };
        }

        public async Task<(bool Success, string Message)> LoginAsync(string username, string password)
        {
            try
            {
                var request = new LoginRequest
                {
                    Username = username,
                    Password = password
                };

                var response = await _httpClient.PostAsJsonAsync("api/login", request);
                var loginResult = await response.Content.ReadFromJsonAsync<LoginResponse>();

                if (response.IsSuccessStatusCode && loginResult != null && loginResult.Success)
                {
                    Token = loginResult.Token;
                    CurrentUser = username;
                    TokenExpiration = loginResult.Expiration;
                    return (true, loginResult.Message);
                }

                Logout();
                return (false, loginResult?.Message ?? $"Error de autenticación (HTTP {(int)response.StatusCode}).");
            }
            catch (Exception ex)
            {
                Logout();
                return (false, $"Error de conexión al intentar iniciar sesión: {ex.Message}");
            }
        }

        public void Logout()
        {
            Token = null;
            CurrentUser = null;
            TokenExpiration = null;
        }
    }
}