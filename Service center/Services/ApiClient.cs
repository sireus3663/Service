using System.IO;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace Service_center.Client.Services;

public class ApiClient
{
    private readonly HttpClient _httpClient;
    private readonly JsonSerializerOptions _jsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        PropertyNameCaseInsensitive = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public string? Token { get; set; }

    public ApiClient()
    {
        _httpClient = new HttpClient();
        _httpClient.Timeout = TimeSpan.FromSeconds(15);
    }

    public async Task<T?> GetAsync<T>(string endpoint)
    {
        return await SendAsync<T>(HttpMethod.Get, endpoint, null);
    }

    public async Task<T?> PostAsync<T>(string endpoint, object? body = null)
    {
        return await SendAsync<T>(HttpMethod.Post, endpoint, body);
    }

    public async Task<T?> PutAsync<T>(string endpoint, object? body = null)
    {
        return await SendAsync<T>(HttpMethod.Put, endpoint, body);
    }

    public async Task<T?> PatchAsync<T>(string endpoint, object? body = null)
    {
        return await SendAsync<T>(HttpMethod.Patch, endpoint, body);
    }

    public async Task<T?> DeleteAsync<T>(string endpoint)
    {
        return await SendAsync<T>(HttpMethod.Delete, endpoint, null);
    }

    public async Task<T?> PostFileAsync<T>(string endpoint, string filePath)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, BuildUrl(endpoint));

        if (!string.IsNullOrEmpty(Token))
            request.Headers.TryAddWithoutValidation("Authorization", $"Bearer {Token}");

        using var form = new MultipartFormDataContent();
        using var stream = File.OpenRead(filePath);
        using var file = new StreamContent(stream);
        form.Add(file, "file", Path.GetFileName(filePath));
        request.Content = form;

        using var response = await _httpClient.SendAsync(request);
        string content = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
            throw new Exception(GetErrorMessage(content));

        if (string.IsNullOrWhiteSpace(content))
            return default;

        return JsonSerializer.Deserialize<T>(content, _jsonOptions);
    }

    private async Task<T?> SendAsync<T>(HttpMethod method, string endpoint, object? body)
    {
        using var request = new HttpRequestMessage(method, BuildUrl(endpoint));

        if (!string.IsNullOrEmpty(Token))
            request.Headers.TryAddWithoutValidation("Authorization", $"Bearer {Token}");

        if (body != null)
        {
            string json = JsonSerializer.Serialize(body, _jsonOptions);
            request.Content = new StringContent(json, Encoding.UTF8, "application/json");
        }

        using var response = await _httpClient.SendAsync(request);
        string content = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
            throw new Exception(GetErrorMessage(content));

        if (string.IsNullOrWhiteSpace(content))
            return default;

        return JsonSerializer.Deserialize<T>(content, _jsonOptions);
    }

    private string BuildUrl(string endpoint)
    {
        return $"{ApiConfig.BaseUrl}/{endpoint.TrimStart('/')}";
    }

    private string GetErrorMessage(string content)
    {
        try
        {
            using var doc = JsonDocument.Parse(content);
            if (doc.RootElement.TryGetProperty("detail", out var detail))
            {
                if (detail.ValueKind == JsonValueKind.String)
                    return detail.GetString() ?? "Ошибка сервера";
                return detail.ToString();
            }
        }
        catch (Exception)
        {
            return "Ошибка сервера";
        }

        return "Ошибка сервера";
    }
}