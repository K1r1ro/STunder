using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Linq;
using System.Text.Json;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Avalonia.Media.Imaging;
using STunder.Shared;
using STunder.Client.Services;

namespace STunder.Client.ViewModels;

// Левое меню
public enum SettingsSection { Profile, Notifications, Account, Appearance, About }

public enum AppTheme { Dark, Light, System }

// Масштаб интерфейса (заглушка)
public enum InterfaceScale { Compact, Medium, Large }

// Модалка "Настройки"
public partial class SettingsViewModel : ObservableObject
{
    private const int MaxDescriptionLength = 500;
    private const int MaxTagLength = 50;
    private readonly ApiClient _api;
    public SettingsViewModel(ApiClient api, UserProfileDto user)
    {
        _api = api;
        User = user;
        _ = LoadAvatarAsync();
        _showTooltips = OnboardingStore.IsEnabled;

        // Навыки-заглушки
        foreach (var tag in user.Tags ?? Array.Empty<string>())
        {
            if(!string.IsNullOrWhiteSpace(tag)) Skills.Add(new FeedTag(tag));
        }
        AboutText = user.Description ?? string.Empty;
    }

    public UserProfileDto User { get; private set; }

    // События для ShellViewModel
    public event Action? CloseRequested;
    public event Action? LogoutRequested;
    public event Action<UserProfileDto>? ProfileUpdated;

    // Навигация
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsProfileSelected))]
    [NotifyPropertyChangedFor(nameof(IsNotificationsSelected))]
    [NotifyPropertyChangedFor(nameof(IsAccountSelected))]
    [NotifyPropertyChangedFor(nameof(IsAppearanceSelected))]
    [NotifyPropertyChangedFor(nameof(IsAboutSelected))]
    [NotifyPropertyChangedFor(nameof(SectionTitle))]
    [NotifyPropertyChangedFor(nameof(SectionSubtitle))]
    private SettingsSection _selectedSection = SettingsSection.Profile;

    public bool IsProfileSelected => SelectedSection == SettingsSection.Profile;
    public bool IsNotificationsSelected => SelectedSection == SettingsSection.Notifications;
    public bool IsAccountSelected => SelectedSection == SettingsSection.Account;
    public bool IsAppearanceSelected => SelectedSection == SettingsSection.Appearance;
    public bool IsAboutSelected => SelectedSection == SettingsSection.About;

    public string SectionTitle => SelectedSection switch
    {
        SettingsSection.Notifications => "Уведомления",
        SettingsSection.Account => "Аккаунт и сессия",
        SettingsSection.Appearance => "Внешний вид",
        SettingsSection.About => "О приложении",
        _ => "Профиль"
    };

    public string SectionSubtitle => SelectedSection switch
    {
        SettingsSection.Notifications => "Выберите, о чём сообщать в приложении",
        SettingsSection.Account => "Аккаунт Journal и активные сессии",
        SettingsSection.Appearance => "Тема, масштаб и доступность интерфейса",
        SettingsSection.About => "Информация о приложении и правовая информация",
        _ => "Данные профиля синхронизируются с платформой Journal"
    };

    [RelayCommand] private void ShowProfile() => SelectedSection = SettingsSection.Profile;
    [RelayCommand] private void ShowNotifications() => SelectedSection = SettingsSection.Notifications;
    [RelayCommand] private void ShowAccount() => SelectedSection = SettingsSection.Account;
    [RelayCommand] private void ShowAppearance() => SelectedSection = SettingsSection.Appearance;
    [RelayCommand] private void ShowAbout() => SelectedSection = SettingsSection.About;

    [RelayCommand] private void Close() => CloseRequested?.Invoke();
    [RelayCommand] private void Logout() => LogoutRequested?.Invoke();

    // Данные пользователя
    public string FullName => string.Join(" ",
        new[] { User.LastName, User.FirstName, User.MiddleName }
            .Where(p => !string.IsNullOrWhiteSpace(p)));

    public string Initials
    {
        get
        {
            var result = string.Empty;
            var last = User.LastName?.Trim();
            var first = User.FirstName?.Trim();
            if (!string.IsNullOrEmpty(last)) result += last[0];
            if (!string.IsNullOrEmpty(first)) result += first[0];
            return result.ToUpperInvariant();
        }
    }

    public string GroupLine => string.IsNullOrWhiteSpace(User.Group) ? "—" : User.Group!;
    public string BranchLine => string.IsNullOrWhiteSpace(User.Branch) ? "—" : User.Branch!;
    public string JournalIdLine => User.JournalId.ToString();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasAvatarImage))]
    private Bitmap? _avatarImage;

    public bool HasAvatarImage => AvatarImage is not null;

    private async Task LoadAvatarAsync()
    {
        AvatarImage = await AvatarLoader.LoadAsync(User.AvatarUrl);
    }

        [ObservableProperty]
    private string _aboutText = string.Empty;

    [ObservableProperty]
    private string _newTag = string.Empty;

    public ObservableCollection<FeedTag> Skills { get; } = new();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasProfileError))]
    private string _profileError = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasProfileSuccess))]
    private string _profileSuccess = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanSaveProfile))]
    private bool _isProfileSaving;

    public bool HasProfileError => !string.IsNullOrWhiteSpace(ProfileError);
    public bool HasProfileSuccess => !string.IsNullOrWhiteSpace(ProfileSuccess);
    public bool CanSaveProfile => !IsProfileSaving;

    [RelayCommand]
    private void AddTag()
    {
        var name = NewTag.Trim();
        if (name.Length == 0) return;
        if (name.Length > MaxTagLength)
        {
            ProfileSuccess = string.Empty;
            ProfileError = $"Название навыка не должно быть длиннее {MaxTagLength} символов";
            return;
        }
        if (Skills.Any(t => t.Name.Equals(name, StringComparison.OrdinalIgnoreCase)))
        {
            NewTag = string.Empty;
            return;
        }

        Skills.Add(new FeedTag(name));
        NewTag = string.Empty;
        ProfileError = string.Empty;
        ProfileSuccess = string.Empty;
    }

    [RelayCommand]
    private void RemoveTag(FeedTag? tag)
    {
        if (tag is null) return;
        Skills.Remove(tag);
        ProfileError = string.Empty;
        ProfileSuccess = string.Empty;
    }

    [RelayCommand]
    private async Task SaveProfile()
    {
        if (IsProfileSaving) return;

        var description = (AboutText ?? string.Empty).Trim();
        var tags = Skills.Select(t => t.Name).ToList();

        ProfileError = string.Empty;
        ProfileSuccess = string.Empty;

        if (description.Length > MaxDescriptionLength)
        {
            ProfileError = $"Описание не должно быть длиннее {MaxDescriptionLength} символов";
            return;
        }
        if (tags.Any(t => t.Length > MaxTagLength))
        {
            ProfileError = $"Название навыка не должно быть длиннее {MaxTagLength} символов";
            return;
        }

        IsProfileSaving = true;
        try
        {
            var saved = await _api.UpdateProfileAsync(new UpdateProfileRequest(
                Description: string.IsNullOrWhiteSpace(description) ? null : description,
                Tags: tags));

            User = saved;
            AboutText = saved.Description ?? string.Empty;
            Skills.Clear();
            foreach (var tag in saved.Tags ?? Array.Empty<string>())
            {
                if (!string.IsNullOrWhiteSpace(tag))
                    Skills.Add(new FeedTag(tag));
            }

            ProfileSuccess = "Профиль сохранён";
            ProfileUpdated?.Invoke(saved);
        }
        catch (UnauthorizedAccessException)
        {
            ProfileError = "Сессия истекла. Войдите заново.";
        }
        catch (Exception ex)
        {
            ProfileError = ExtractError(ex);
        }
        finally
        {
            IsProfileSaving = false;
        }
    }

    private static string ExtractError(Exception ex)
    {
        var message = ex.Message;
        var start = message.IndexOf('{');
        if (start >= 0)
        {
            try
            {
                using var doc = JsonDocument.Parse(message[start..]);
                if (doc.RootElement.TryGetProperty("error", out var error)
                    && error.ValueKind == JsonValueKind.String)
                {
                    var text = error.GetString();
                    if (!string.IsNullOrWhiteSpace(text)) return text!;
                }
            }
            catch (JsonException)
            {
            }
        }
        return string.IsNullOrWhiteSpace(message) ? "Не удалось сохранить профиль" : message;
    }

    // Уведомления
    public event Action? NotificationSettingsChanged;

    [ObservableProperty][NotifyPropertyChangedFor(nameof(NotificationsSummary))] private bool _newLike = NotificationSettingsStore.NewLike;
    [ObservableProperty][NotifyPropertyChangedFor(nameof(NotificationsSummary))] private bool _importantLike = NotificationSettingsStore.ImportantLike;
    [ObservableProperty][NotifyPropertyChangedFor(nameof(NotificationsSummary))] private bool _newMessages = NotificationSettingsStore.NewMessages;
    [ObservableProperty][NotifyPropertyChangedFor(nameof(NotificationsSummary))] private bool _systemNotifications = NotificationSettingsStore.SystemNotifications;

    public string NotificationsSummary =>
        $"{new[] { NewLike, ImportantLike, NewMessages, SystemNotifications }.Count(x => x)} из 4 включены";

    partial void OnNewLikeChanged(bool value) => SaveNotificationSettings();
    partial void OnImportantLikeChanged(bool value) => SaveNotificationSettings();
    partial void OnNewMessagesChanged(bool value) => SaveNotificationSettings();
    partial void OnSystemNotificationsChanged(bool value) => SaveNotificationSettings();

    private void SaveNotificationSettings()
    {
        NotificationSettingsStore.Save(NewLike, ImportantLike, NewMessages, SystemNotifications);
        NotificationSettingsChanged?.Invoke();
    }

    // Внешний вид
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsDarkTheme))]
    [NotifyPropertyChangedFor(nameof(IsLightTheme))]
    [NotifyPropertyChangedFor(nameof(IsSystemTheme))]
    private AppTheme _selectedTheme = ThemeStore.Load();

    public bool IsDarkTheme => SelectedTheme == AppTheme.Dark;
    public bool IsLightTheme => SelectedTheme == AppTheme.Light;
    public bool IsSystemTheme => SelectedTheme == AppTheme.System;

    [RelayCommand] private void SetDarkTheme() => SelectedTheme = AppTheme.Dark;
    [RelayCommand] private void SetLightTheme() => SelectedTheme = AppTheme.Light;
    [RelayCommand] private void SetSystemTheme() => SelectedTheme = AppTheme.System;

    // Смена темы
    partial void OnSelectedThemeChanged(AppTheme value)
    {
        ThemeStore.Save(value);
        var app = Avalonia.Application.Current;
        if (app is null) return;

        var variant = value switch
        {
            AppTheme.Light => Avalonia.Styling.ThemeVariant.Light,
            AppTheme.System => Avalonia.Styling.ThemeVariant.Default,
            _ => Avalonia.Styling.ThemeVariant.Dark
        };

        Avalonia.Controls.Control? root = null;
        if (app.ApplicationLifetime is Avalonia.Controls.ApplicationLifetimes.IClassicDesktopStyleApplicationLifetime desktop)
            root = desktop.MainWindow?.Content as Avalonia.Controls.Control;

        if (root is null)
        {
            app.RequestedThemeVariant = variant;
            return;
        }

        _themeTimer?.Stop();
        root.Opacity = 0;

        _themeTimer = new Avalonia.Threading.DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(160)
        };
        _themeTimer.Tick += (_, _) =>
        {
            _themeTimer!.Stop();
            app.RequestedThemeVariant = variant;
            root.Opacity = 1;
        };
        _themeTimer.Start();
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsCompactScale))]
    [NotifyPropertyChangedFor(nameof(IsMediumScale))]
    [NotifyPropertyChangedFor(nameof(IsLargeScale))]
    private InterfaceScale _selectedScale = InterfaceScale.Medium;

    public bool IsCompactScale => SelectedScale == InterfaceScale.Compact;
    public bool IsMediumScale => SelectedScale == InterfaceScale.Medium;
    public bool IsLargeScale => SelectedScale == InterfaceScale.Large;

    [RelayCommand] private void SetCompactScale() => SelectedScale = InterfaceScale.Compact;
    [RelayCommand] private void SetMediumScale() => SelectedScale = InterfaceScale.Medium;
    [RelayCommand] private void SetLargeScale() => SelectedScale = InterfaceScale.Large;

    [ObservableProperty] private bool _reduceAnimations;
    [ObservableProperty] private bool _showTooltips = true;

    partial void OnShowTooltipsChanged(bool value)
    {
        if (value) OnboardingStore.EnableOnce();
        else OnboardingStore.Disable();
    }

    private Avalonia.Threading.DispatcherTimer? _themeTimer;

    // Заглушки
    [RelayCommand] private void CheckUpdates() { /* TODO: обновления — вне MVP */ }
    [RelayCommand] private void OpenSupport() { /* TODO: ссылка на поддержку */ }
    [RelayCommand] private void OpenPrivacy() { /* TODO: политика конфиденциальности */ }
    [RelayCommand] private void OpenTerms() { /* TODO: пользовательское соглашение */ }
}