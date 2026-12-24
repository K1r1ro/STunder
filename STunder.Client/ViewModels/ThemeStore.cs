using System;
using System.IO;

namespace STunder.Client.ViewModels;

public static class ThemeStore
{
    private static readonly string FilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "STunder", "theme");

    public static AppTheme Load()
    {
        try
        {
            if (File.Exists(FilePath))
            {
                var text = File.ReadAllText(FilePath).Trim();
                if (Enum.TryParse<AppTheme>(text, ignoreCase: true, out var theme)
                    && Enum.IsDefined(theme))
                    return theme;
            }
        }
        catch (Exception)
        {
        }
        return AppTheme.Dark;
    }

    public static void Save(AppTheme theme)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            File.WriteAllText(FilePath, theme.ToString());
        }
        catch (Exception)
        {
        }
    }

    public static Avalonia.Styling.ThemeVariant ToVariant(AppTheme theme) => theme switch
    {
        AppTheme.Light => Avalonia.Styling.ThemeVariant.Light,
        AppTheme.System => Avalonia.Styling.ThemeVariant.Default,
        _ => Avalonia.Styling.ThemeVariant.Dark
    };
}