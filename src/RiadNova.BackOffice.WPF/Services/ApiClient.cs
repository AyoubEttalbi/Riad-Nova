using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using RiadNova.Application.DTOs;

namespace RiadNova.BackOffice.WPF.Services;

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

    public Task<T?> GetAsync<T>(string url, CancellationToken ct = default)
        => _httpClient.GetFromJsonAsync<T>(url, ct);

    public async Task<T?> PostAsync<T>(string url, object body, CancellationToken ct = default)
    {
        var response = await _httpClient.PostAsJsonAsync(url, body, ct);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<T>(ct);
    }

    public async Task PostNoResultAsync(string url, object? body = null, CancellationToken ct = default)
    {
        var response = body is null
            ? await _httpClient.PostAsync(url, null, ct)
            : await _httpClient.PostAsJsonAsync(url, body, ct);
        response.EnsureSuccessStatusCode();
    }

    public async Task<T?> PatchAsync<T>(string url, object body, CancellationToken ct = default)
    {
        var response = await _httpClient.PatchAsJsonAsync(url, body, ct);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<T>(ct);
    }

    public async Task DeleteAsync(string url, CancellationToken ct = default)
    {
        var response = await _httpClient.DeleteAsync(url, ct);
        response.EnsureSuccessStatusCode();
    }

    public async Task<byte[]> GetBytesAsync(string url, CancellationToken ct = default)
        => await _httpClient.GetByteArrayAsync(url, ct);
}
