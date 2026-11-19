using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Datatrace.Wpf.Models;

namespace Datatrace.Wpf.Services;

public class ApiService
{
    private readonly HttpClient _httpClient;
    private string? _jwtToken;

    public ApiService(string baseUrl = "http://localhost:5000")
    {
        _httpClient = new HttpClient
        {
            BaseAddress = new Uri(baseUrl)
        };
    }

    public void SetToken(string token)
    {
        _jwtToken = token;
        _httpClient.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", token);
    }

    public void ClearToken()
    {
        _jwtToken = null;
        _httpClient.DefaultRequestHeaders.Authorization = null;
    }

    public async Task<TResponse?> GetAsync<TResponse>(string endpoint)
    {
        var response = await _httpClient.GetAsync(endpoint);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<TResponse>();
    }

    public async Task<TResponse?> PostAsync<TRequest, TResponse>(string endpoint, TRequest payload)
    {
        var response = await _httpClient.PostAsJsonAsync(endpoint, payload);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<TResponse>();
    }
    public async Task<bool> LoginAsync(string username, string password, string loginEndpoint = "api/auth/login")
    {
        var request = new LoginRequest(username, password);
        var response = await _httpClient.PostAsJsonAsync(loginEndpoint, request);

        if (!response.IsSuccessStatusCode)
        {
            ClearToken();
            return false;
        }

        var result = await response.Content.ReadFromJsonAsync<LoginResponse>();
        if (string.IsNullOrWhiteSpace(result?.Token))
        {
            ClearToken();
            return false;
        }

        SetToken(result.Token);
        return true;
    }
}
