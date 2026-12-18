using System;
using System.IO;
using System.Text.Json;

namespace STunder.Client.Services;

// Адрес сервера берётся из appsettings.json рядом с exe. Менять — там, без пересборки.
public partial class ApiClient
{
    private const string FallbackServerUrl = "http://localhost:5080";

    public string ServerUrl { get; }

    public ApiClient()
    {
        ServerUrl = ReadServerUrl();
    }

    private static string ReadServerUrl()
    {
        try
        {
            var path = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
            if (!File.Exists(path))
            {
                return FallbackServerUrl;
            }

            using var stream = File.OpenRead(path);
            using var document = JsonDocument.Parse(stream);

            return document.RootElement.TryGetProperty("ServerUrl", out var value)
                ? value.GetString() ?? FallbackServerUrl
                : FallbackServerUrl;
        }
        catch (Exception)
        {
            return FallbackServerUrl;
        }
    }
}
