using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace STunder.Client.Services;

/// <summary>
/// Хранит access-токен между запусками приложения.
/// Файл лежит в %LOCALAPPDATA%\STunder\session.bin и зашифрован DPAPI
/// под текущего пользователя Windows.
/// </summary>
public sealed class SessionStore
{
    private readonly string _filePath;

    public SessionStore()
    {
        _filePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "STunder",
            "session.bin");
    }

    public bool IsSupported => OperatingSystem.IsWindows();

    public void Save(string token)
    {
        if (!IsSupported || string.IsNullOrWhiteSpace(token))
            return;

        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_filePath)!);

            var plain = Encoding.UTF8.GetBytes(token);
            var encrypted = ProtectedData.Protect(plain, null, DataProtectionScope.CurrentUser);
            File.WriteAllBytes(_filePath, encrypted);
        }
        catch (Exception)
        {
            // Не смогли сохранить — вход всё равно не должен падать.
        }
    }

    public string? Load()
    {
        if (!IsSupported || !File.Exists(_filePath))
            return null;

        try
        {
            var encrypted = File.ReadAllBytes(_filePath);
            var plain = ProtectedData.Unprotect(encrypted, null, DataProtectionScope.CurrentUser);
            var token = Encoding.UTF8.GetString(plain);
            return string.IsNullOrWhiteSpace(token) ? null : token;
        }
        catch (Exception)
        {
            // Файл повреждён или создан другим пользователем — сессии считаем, нет.
            Clear();
            return null;
        }
    }

    public void Clear()
    {
        try
        {
            if (File.Exists(_filePath))
                File.Delete(_filePath);
        }
        catch (Exception)
        {
            // Не критично: при следующем Load токен всё равно проверит сервер.
        }
    }
}