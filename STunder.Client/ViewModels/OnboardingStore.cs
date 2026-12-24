using System;
using System.IO;

namespace STunder.Client.ViewModels;

public static class OnboardingStore
{
    private static readonly string FilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "STunder", "onboarding.seen");

    public static bool IsEnabled { get; private set; } = true;
    public static bool HasSeen { get; private set; }

    static OnboardingStore()
    {
        try
        {
            if (!File.Exists(FilePath)) return;
            var parts = File.ReadAllText(FilePath).Split('|');
            if (parts.Length == 2)
            {
                IsEnabled = parts[0] == "1";
                HasSeen = parts[1] == "1";
            }
        }
        catch (Exception)
        {
        }
    }

    public static bool ShouldShow => IsEnabled && !HasSeen;

    // Включили тумблер — показать один раз при следующем запуске
    public static void EnableOnce()
    {
        IsEnabled = true;
        HasSeen = false;
        Save();
    }

    public static void Disable()
    {
        IsEnabled = false;
        Save();
    }

    // Обучалка закрыта — больше сама не появится
    public static void MarkSeen()
    {
        HasSeen = true;
        IsEnabled = false;
        Save();
    }

    private static void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            File.WriteAllText(FilePath, $"{(IsEnabled ? "1" : "0")}|{(HasSeen ? "1" : "0")}");
        }
        catch (Exception)
        {
        }
    }
}