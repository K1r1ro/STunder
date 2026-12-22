using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Threading.Tasks;
using Avalonia.Media.Imaging;

namespace STunder.Client.ViewModels;

// Загрузка и кэширование аватарок
internal static class AvatarLoader
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(10) };
    private static readonly Dictionary<string, Task<Bitmap?>> Cache = new();

    public static Task<Bitmap?> LoadAsync(string? url, int width = 160)
    {
        if (string.IsNullOrWhiteSpace(url))
            return Task.FromResult<Bitmap?>(null);

        lock (Cache)
        {
            if (!Cache.TryGetValue(url, out var task))
            {
                task = DownloadAsync(url, width);
                Cache[url] = task;
            }
            return task;
        }
    }

    private static async Task<Bitmap?> DownloadAsync(string url, int width)
    {
        try
        {
            var bytes = await Http.GetByteArrayAsync(url).ConfigureAwait(false);
            using var stream = new MemoryStream(bytes);
            return Bitmap.DecodeToWidth(stream, width);
        }
        catch
        {
            return null;
        }
    }
}