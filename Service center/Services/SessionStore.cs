using System;
using System.IO;
using System.Text.Json;

namespace Service_center.Client.Services;

public static class SessionStore
{
    private class SessionFile
    {
        public string Token { get; set; } = string.Empty;
        public string ServerUrl { get; set; } = string.Empty;
    }

    private static readonly string FilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "ServiceCenter",
        "session.json");

    public static string? LoadToken()
    {
        var data = Read();
        return string.IsNullOrWhiteSpace(data?.Token) ? null : data.Token;
    }

    public static string? LoadServerUrl()
    {
        var data = Read();
        return string.IsNullOrWhiteSpace(data?.ServerUrl) ? null : data.ServerUrl;
    }

    public static void SaveToken(string token)
    {
        var data = Read() ?? new SessionFile();
        data.Token = token;
        Write(data);
    }

    public static void SaveServerUrl(string serverUrl)
    {
        var data = Read() ?? new SessionFile();
        data.ServerUrl = serverUrl;
        Write(data);
    }

    public static void Clear()
    {
        try
        {
            var data = Read();
            if (!string.IsNullOrWhiteSpace(data?.ServerUrl))
            {
                Write(new SessionFile { ServerUrl = data.ServerUrl });
                return;
            }

            if (File.Exists(FilePath))
                File.Delete(FilePath);
        }
        catch (Exception)
        {
        }
    }

    private static SessionFile? Read()
    {
        try
        {
            if (!File.Exists(FilePath))
                return null;

            var content = File.ReadAllText(FilePath);
            if (string.IsNullOrWhiteSpace(content))
                return null;

            return JsonSerializer.Deserialize<SessionFile>(content);
        }
        catch (Exception)
        {
            return null;
        }
    }

    private static void Write(SessionFile data)
    {
        try
        {
            var directory = Path.GetDirectoryName(FilePath);
            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);

            var content = JsonSerializer.Serialize(data);
            File.WriteAllText(FilePath, content);
        }
        catch (Exception)
        {
        }
    }
}
