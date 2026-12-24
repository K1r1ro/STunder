using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;

namespace STunder.Client.ViewModels;

// Звук уведомления из Assets/notification.wav:
// Windows - winmm PlaySound, macOS - afplay, Linux - paplay/aplay.
public static class NotificationSound
{
    private static readonly string FilePath = Path.Combine(
        AppContext.BaseDirectory, "Assets", "notification.wav");

    public static void Play()
    {
        try
        {
            if (!File.Exists(FilePath)) return;

            if (OperatingSystem.IsWindows())
                PlaySound(FilePath, IntPtr.Zero, SndFileName | SndAsync | SndNoDefault);
            else if (OperatingSystem.IsMacOS())
                StartProcess("afplay", FilePath);
            else
                PlayLinux(FilePath);
        }
        catch
        {
        }
    }

    [DllImport("winmm.dll", CharSet = CharSet.Unicode, EntryPoint = "PlaySoundW")]
    private static extern bool PlaySound(string? pszSound, IntPtr hmod, uint fdwSound);

    private const uint SndAsync = 0x0001;
    private const uint SndNoDefault = 0x0002;
    private const uint SndFileName = 0x00020000;

    private static void PlayLinux(string path)
    {
        try
        {
            StartProcess("paplay", path);
        }
        catch
        {
            StartProcess("aplay", "-q", path);
        }
    }

    private static void StartProcess(string program, params string[] args)
    {
        var psi = new ProcessStartInfo(program)
        {
            UseShellExecute = false,
            CreateNoWindow = true
        };
        foreach (var arg in args)
            psi.ArgumentList.Add(arg);

        using var _ = Process.Start(psi);
    }
}