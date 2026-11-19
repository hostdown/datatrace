using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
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

    public async Task PutAsync<TRequest>(string endpoint, TRequest payload)
    {
        var response = await _httpClient.PutAsJsonAsync(endpoint, payload);
        response.EnsureSuccessStatusCode();
    }

    public async Task DeleteAsync(string endpoint)
    {
        var response = await _httpClient.DeleteAsync(endpoint);
        response.EnsureSuccessStatusCode();
    }

    public async Task<string> UploadCsvAsync(string filePath, string endpoint = "api/telemetry/upload-csv")
    {
        using var form = new MultipartFormDataContent();
        await using var fileStream = File.OpenRead(filePath);
        using var streamContent = new StreamContent(fileStream);
        streamContent.Headers.ContentType = new MediaTypeHeaderValue("text/csv");

        form.Add(streamContent, "file", Path.GetFileName(filePath));

        var response = await _httpClient.PostAsync(endpoint, form);
        var rawBody = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException($"Error {(int)response.StatusCode}: {rawBody}");
        }

        return rawBody;
    }

    public async Task<(bool Success, string Answer, string Info)> PostMcpQueryAsync(string prompt, string endpoint = "api/mcp/query")
    {
        var response = await _httpClient.PostAsJsonAsync(endpoint, new { Prompt = prompt });
        var rawBody = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
        {
            return (false, $"Error {(int)response.StatusCode}: {rawBody}", "Error HTTP");
        }

        using var doc = JsonDocument.Parse(rawBody);
        var root = doc.RootElement;

        bool success = true;
        string? error = null;
        string? answer = null;
        string? routeInfo = null;

        foreach (var prop in root.EnumerateObject())
        {
            if (prop.Name.Equals("Success", StringComparison.OrdinalIgnoreCase) && prop.Value.ValueKind is JsonValueKind.True or JsonValueKind.False)
                success = prop.Value.GetBoolean();
            else if (prop.Name.Equals("Error", StringComparison.OrdinalIgnoreCase) && prop.Value.ValueKind == JsonValueKind.String)
                error = prop.Value.GetString();
            else if ((prop.Name.Equals("Answer", StringComparison.OrdinalIgnoreCase)
                   || prop.Name.Equals("Response", StringComparison.OrdinalIgnoreCase)
                   || prop.Name.Equals("Message", StringComparison.OrdinalIgnoreCase)
                   || prop.Name.Equals("Result", StringComparison.OrdinalIgnoreCase)
                   || prop.Name.Equals("Content", StringComparison.OrdinalIgnoreCase))
                   && prop.Value.ValueKind == JsonValueKind.String)
                answer ??= prop.Value.GetString();
            else if ((prop.Name.Equals("RoutingMode", StringComparison.OrdinalIgnoreCase)
                   || prop.Name.Equals("Source", StringComparison.OrdinalIgnoreCase)
                   || prop.Name.Equals("Provider", StringComparison.OrdinalIgnoreCase))
                   && prop.Value.ValueKind == JsonValueKind.String)
                routeInfo ??= prop.Value.GetString();
        }

        if (!success)
            return (false, error ?? "El servidor MCP devolvió un error sin detalle.", routeInfo ?? "MCP");

        return (true, answer ?? rawBody, routeInfo ?? "MCP / LLM");
    }

    public async Task<(bool Success, string Detail)> LoginAsync(string username, string password, string loginEndpoint = "api/login")
    {
        var request = new LoginRequest(username, password);
        var response = await _httpClient.PostAsJsonAsync(loginEndpoint, request);
        var rawBody = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
        {
            ClearToken();
            return (false, $"Error {(int)response.StatusCode}: {rawBody}");
        }

        var result = JsonSerializer.Deserialize<LoginResponse>(
            rawBody,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

        if (string.IsNullOrWhiteSpace(result?.Token))
        {
            ClearToken();
            return (false, $"Respuesta 200 sin token válido: {rawBody}");
        }

        SetToken(result.Token);
        return (true, "Autenticación correcta. Token JWT aplicado a HttpClient.");
    }
}