using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Net.Http;
using System.Threading.Tasks;

namespace Service_center.Client.Services;

public static class PhotoLoader
{
    private static readonly HttpClient _http = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
    private static readonly Dictionary<string, Image?> _cache = new Dictionary<string, Image?>();

    public static async Task<Image?> LoadAsync(string? url)
    {
        if (string.IsNullOrWhiteSpace(url))
            return null;

        string fullUrl;
        if (url.StartsWith("http", StringComparison.OrdinalIgnoreCase))
            fullUrl = url;
        else if (url.StartsWith("/"))
            fullUrl = ApiConfig.ServerUrl + url;
        else
            fullUrl = ApiConfig.ServerUrl + "/" + url;

        if (_cache.TryGetValue(fullUrl, out var cached))
            return cached;

        try
        {
            var bytes = await _http.GetByteArrayAsync(fullUrl);
            using (var ms = new MemoryStream(bytes))
            using (var img = Image.FromStream(ms))
            {
                var copy = new Bitmap(img);
                _cache[fullUrl] = copy;
                return copy;
            }
        }
        catch (Exception)
        {
            return null;
        }
    }
}