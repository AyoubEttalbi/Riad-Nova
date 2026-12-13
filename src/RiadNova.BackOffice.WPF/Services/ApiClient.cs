using System.IO;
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

    public Uri BaseAddress => _httpClient.BaseAddress!;

    public string? FullName { get; private set; }
    public IReadOnlyList<string> Roles { get; private set; } = [];
    public bool IsAuthenticated => _httpClient.DefaultRequestHeaders.Authorization is not null;

    public async Task<bool> LoginAsync(string email, string password, CancellationToken ct = default)
    {
        using var response = await _httpClient.PostAsJsonAsync("api/auth/login", new LoginRequest(email, password), ct);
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
        using var response = await _httpClient.GetAsync(url, ct);
        await EnsureSuccessAsync(response);
        return await response.Content.ReadFromJsonAsync<T>(ct);
    }

    public async Task<T?> PostAsync<T>(string url, object body, CancellationToken ct = default)
    {
        using var response = await _httpClient.PostAsJsonAsync(url, body, ct);
        await EnsureSuccessAsync(response);
        return await response.Content.ReadFromJsonAsync<T>(ct);
    }

    public async Task PostNoResultAsync(string url, object? body = null, CancellationToken ct = default)
    {
        using var response = body is null
            ? await _httpClient.PostAsync(url, null, ct)
            : await _httpClient.PostAsJsonAsync(url, body, ct);
        await EnsureSuccessAsync(response);
    }

    public async Task<T?> PatchAsync<T>(string url, object body, CancellationToken ct = default)
    {
        using var response = await _httpClient.PatchAsJsonAsync(url, body, ct);
        await EnsureSuccessAsync(response);
        return await response.Content.ReadFromJsonAsync<T>(ct);
    }

    public async Task DeleteAsync(string url, CancellationToken ct = default)
    {
        using var response = await _httpClient.DeleteAsync(url, ct);
        await EnsureSuccessAsync(response);
    }

    public async Task<T?> PutAsync<T>(string url, object body, CancellationToken ct = default)
    {
        using var response = await _httpClient.PutAsJsonAsync(url, body, ct);
        await EnsureSuccessAsync(response);
        return await response.Content.ReadFromJsonAsync<T>(ct);
    }

    public async Task<IReadOnlyList<string>> UploadImagesAsync(string url, IEnumerable<string> filePaths, CancellationToken ct = default)
    {
        using var content = new MultipartFormDataContent();
        var streams = new List<Stream>();
        try
        {
            foreach (var path in filePaths)
            {
                var stream = File.OpenRead(path);
                streams.Add(stream);
                var part = new StreamContent(stream);
                part.Headers.ContentType = new MediaTypeHeaderValue(Path.GetExtension(path).ToLowerInvariant() switch
                {
                    ".png" => "image/png",
                    ".gif" => "image/gif",
                    ".webp" => "image/webp",
                    _ => "image/jpeg"
                });
                content.Add(part, "files", Path.GetFileName(path));
            }

            using var response = await _httpClient.PostAsync(url, content, ct);
            await EnsureSuccessAsync(response);
            var result = await response.Content.ReadFromJsonAsync<UploadResult>(ct);
            return result?.Urls ?? [];
        }
        finally
        {
            foreach (var stream in streams)
                stream.Dispose();
        }
    }

    private record UploadResult(List<string> Urls);

    public async Task<T?> PostFileAsync<T>(string url, string filePath, string fieldName = "file", CancellationToken ct = default)
    {
        using var content = new MultipartFormDataContent();
        await using var stream = File.OpenRead(filePath);
        content.Add(new StreamContent(stream), fieldName, Path.GetFileName(filePath));
        using var response = await _httpClient.PostAsync(url, content, ct);
        await EnsureSuccessAsync(response);
        return await response.Content.ReadFromJsonAsync<T>(ct);
    }

    public async Task<byte[]> GetBytesAsync(string url, CancellationToken ct = default)
    {
        using var response = await _httpClient.GetAsync(url, ct);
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
            if (document.RootElement.TryGetProperty("detail", out var problemDetail)
                && problemDetail.ValueKind == JsonValueKind.String)
                detail = problemDetail.GetString() ?? detail;
            else if (document.RootElement.TryGetProperty("message", out var message)
                && message.ValueKind == JsonValueKind.String)
                detail = message.GetString() ?? detail;
            else if (document.RootElement.TryGetProperty("errors", out var errors)
                && errors.ValueKind == JsonValueKind.Array)
                detail = string.Join("; ", errors.EnumerateArray().Select(item => item.GetString() ?? string.Empty));
        }
        catch (JsonException)
        {
        }

        throw new ApiClientException(response.StatusCode, detail);
    }
}
