using System;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;

namespace Service_center.Client.Services;

public static class ApiConfig
{
    public const string DefaultServerUrl = "http://127.0.0.1:8000";
    public static string ServerUrl { get; private set; } = DefaultServerUrl;
    public static string BaseUrl => ServerUrl + "/api";

    public static void ApplyServerUrl(string url)
    {
        var normalized = Normalize(url);
        ServerUrl = string.IsNullOrEmpty(normalized) ? DefaultServerUrl : normalized;
    }

    public static async Task<bool> PingAsync(string serverUrl)
    {
        try
        {
            var url = Normalize(serverUrl);
            if (string.IsNullOrEmpty(url))
                return false;

            using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };
            using var response = await client.GetAsync(url + "/api/health");
            if (!response.IsSuccessStatusCode)
                return false;

            var content = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(content);
            return doc.RootElement.TryGetProperty("status", out var status)
                && status.ValueKind == JsonValueKind.String
                && string.Equals(status.GetString(), "ok", StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception)
        {
            return false;
        }
    }

    public static string Normalize(string? url)
    {
        var normalized = (url ?? string.Empty).Trim().TrimEnd('/');
        if (string.IsNullOrEmpty(normalized))
            return string.Empty;
        if (!normalized.Contains("://"))
            normalized = "http://" + normalized;
        return normalized;
    }
}
