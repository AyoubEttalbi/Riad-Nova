using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using RiadNova.Application.DTOs;

namespace RiadNova.BackOffice.WPF.Services;

public class ApiClientException(HttpStatusCode status, string message) : Exception(message)
{
    public HttpStatusCode Status { get; } = status;
}

public class ApiClient
{
    private readonly HttpClient _httpClient;

    public ApiClient()
    {
        var baseUrl = Environment.GetEnvironmentVariable("RIADNOVA_API_URL") ?? "http://localhost:5080";
        _httpClient = new HttpClient { BaseAddress = new Uri(baseUrl) };
    }

    public string? FullName { get; private set; }
    public IReadOnlyList<string> Roles { get; private set; } = [];
    public bool IsAuthenticated => _httpClient.DefaultRequestHeaders.Authorization is not null;

    public async Task<bool> LoginAsync(string email, string password, CancellationToken ct = default)
    {
        var response = await _httpClient.PostAsJsonAsync("api/auth/login", new LoginRequest(email, password), ct);
        if (!response.IsSuccessStatusCode)
            return false;

        var login = await response.Content.ReadFromJsonAsync<LoginResponse>(ct);
        if (login is null)
            return false;

        FullName = login.FullName;
        Roles = login.Roles;
        _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login.Token);
        return true;
    }

    public async Task<T?> GetAsync<T>(string url, CancellationToken ct = default)
    {
        var response = await _httpClient.GetAsync(url, ct);
        await EnsureSuccessAsync(response);
        return await response.Content.ReadFromJsonAsync<T>(ct);
    }

    public async Task<T?> PostAsync<T>(string url, object body, CancellationToken ct = default)
    {
        var response = await _httpClient.PostAsJsonAsync(url, body, ct);
        await EnsureSuccessAsync(response);
        return await response.Content.ReadFromJsonAsync<T>(ct);
    }

    public async Task PostNoResultAsync(string url, object? body = null, CancellationToken ct = default)
    {
        var response = body is null
            ? await _httpClient.PostAsync(url, null, ct)
            : await _httpClient.PostAsJsonAsync(url, body, ct);
        await EnsureSuccessAsync(response);
    }

    public async Task<T?> PatchAsync<T>(string url, object body, CancellationToken ct = default)
    {
        var response = await _httpClient.PatchAsJsonAsync(url, body, ct);
        await EnsureSuccessAsync(response);
        return await response.Content.ReadFromJsonAsync<T>(ct);
    }

    public async Task DeleteAsync(string url, CancellationToken ct = default)
    {
        var response = await _httpClient.DeleteAsync(url, ct);
        await EnsureSuccessAsync(response);
    }

    public async Task<byte[]> GetBytesAsync(string url, CancellationToken ct = default)
    {
        var response = await _httpClient.GetAsync(url, ct);
        await EnsureSuccessAsync(response);
        return await response.Content.ReadAsByteArrayAsync(ct);
    }

    private static async Task EnsureSuccessAsync(HttpResponseMessage response)
    {
        if (response.IsSuccessStatusCode)
            return;

        var detail = response.StatusCode.ToString();
        try
        {
            var text = await response.Content.ReadAsStringAsync();
            using var document = JsonDocument.Parse(text);
            if (document.RootElement.TryGetProperty("detail", out var problemDetail))
                detail = problemDetail.GetString() ?? detail;
            else if (document.RootElement.TryGetProperty("message", out var message))
                detail = message.GetString() ?? detail;
        }
        catch (JsonException)
        {
        }

        throw new ApiClientException(response.StatusCode, detail);
    }
}
