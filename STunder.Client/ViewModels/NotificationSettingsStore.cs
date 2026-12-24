using System;
using System.IO;

namespace STunder.Client.ViewModels;

// Сохранение переключателей уведомлений из настроек.
public static class NotificationSettingsStore
{
    private static readonly string FilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "STunder", "notifications");

    public static bool NewLike { get; private set; } = true;
    public static bool ImportantLike { get; private set; } = true;
    public static bool NewMessages { get; private set; } = true;
    public static bool SystemNotifications { get; private set; }

    static NotificationSettingsStore() => Load();

    // Включён ли показ/звук уведомлений данного kind.
    public static bool IsEnabled(string kind) => kind switch
    {
        "response" => NewLike,
        "match" => ImportantLike,
        "message" => NewMessages,
        _ => SystemNotifications
    };

    private static void Load()
    {
        try
        {
            if (!File.Exists(FilePath)) return;
            var parts = File.ReadAllText(FilePath).Trim().Split('|');
            if (parts.Length < 4) return;
            if (bool.TryParse(parts[0], out var newLike)) NewLike = newLike;
            if (bool.TryParse(parts[1], out var importantLike)) ImportantLike = importantLike;
            if (bool.TryParse(parts[2], out var newMessages)) NewMessages = newMessages;
            if (bool.TryParse(parts[3], out var systemNotifications)) SystemNotifications = systemNotifications;
        }
        catch (Exception)
        {
        }
    }

    public static void Save(bool newLike, bool importantLike, bool newMessages, bool systemNotifications)
    {
        NewLike = newLike;
        ImportantLike = importantLike;
        NewMessages = newMessages;
        SystemNotifications = systemNotifications;

        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            File.WriteAllText(FilePath,
                $"{NewLike}|{ImportantLike}|{NewMessages}|{SystemNotifications}");
        }
        catch (Exception)
        {
        }
    }
}
