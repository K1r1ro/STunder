using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using STunder.Client.Services;
using STunder.Shared;

namespace STunder.Client.ViewModels;

public partial class NotificationItem : ObservableObject
{
    public NotificationItem(NotificationDto dto)
    {
        Id = dto.Id;
        Kind = dto.Kind ?? string.Empty;
        Text = string.IsNullOrWhiteSpace(dto.Text) ? "Без текста" : dto.Text;
        QuestionnaireId = dto.QuestionnaireId;
        ResponseId = dto.ResponseId;
        ChatId = dto.ChatId;
        CreatedAtLocal = dto.CreatedAt.Kind == DateTimeKind.Utc
            ? dto.CreatedAt.ToLocalTime()
            : DateTime.SpecifyKind(dto.CreatedAt, DateTimeKind.Local);
        IsUnread = !dto.IsRead;
        Title = Kind switch
        {
            "response" => "Новый отклик",
            "match" => "Взаимный отклик",
            "message" => "Новое сообщение",
            _ => "Уведомление"
        };
        TimeText = FormatTime(CreatedAtLocal, Kind, dto.ChatTitle);
    }

    public int Id { get; }
    public string Kind { get; }
    public string Title { get; }
    public string Text { get; }
    public int? QuestionnaireId { get; }
    public int? ResponseId { get; }
    public int? ChatId { get; }
    public DateTime CreatedAtLocal { get; }
    public string TimeText { get; }

    public bool IsResponse => Kind == "response";
    public bool IsMatch => Kind == "match";
    public bool IsMessage => Kind == "message";
    public bool IsOther => !IsResponse && !IsMatch && !IsMessage;

    // «Профиль» — открыть мини-профиль откликнувшегося
    public bool HasProfileAction => IsResponse && QuestionnaireId.HasValue && ResponseId.HasValue;

    // «Отклик» / «✕» — принять или отклонить отклик (только пока уведомление не прочитано)
    public bool HasResponseAction => IsResponse && ResponseId.HasValue && IsUnread;

    public bool HasChatAction => (IsMatch || IsMessage) && ChatId.HasValue;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasResponseAction))]
    private bool _isUnread;

    public string GroupHeader { get; set; } = string.Empty;
    public bool ShowGroupHeader { get; set; }

    private static string FormatTime(DateTime local, string kind, string? chatTitle)
    {
        var now = DateTime.Now;
        var diff = now - local;
        string ago;

        if (local.Date == now.Date)
        {
            if (diff.TotalMinutes < 1) ago = "только что";
            else if (diff.TotalMinutes < 60)
            {
                var minutes = Math.Max(1, (int)diff.TotalMinutes);
                ago = $"{minutes} {MinutesWord(minutes)} назад";
            }
            else
            {
                ago = local.ToString("HH:mm");
            }
        }
        else if (local.Date == now.Date.AddDays(-1))
        {
            ago = $"вчера, {local:HH:mm}";
        }
        else
        {
            ago = local.ToString("dd.MM.yyyy");
        }

        return kind switch
        {
            "response" or "match" => $"{ago} · отклики",
            "message" => string.IsNullOrWhiteSpace(chatTitle)
                ? $"{ago} · чат"
                : $"{ago} · чат «{chatTitle}»",
            _ => ago
        };
    }

    private static string MinutesWord(int n)
    {
        var mod10 = n % 10;
        var mod100 = n % 100;
        if (mod10 == 1 && mod100 != 11) return "минуту";
        if (mod10 is >= 2 and <= 4 && (mod100 < 12 || mod100 > 14)) return "минуты";
        return "минут";
    }
}

public partial class NotificationsViewModel : ObservableObject
{
    private readonly ApiClient _api;
    private readonly DispatcherTimer _timer;
    private bool _loading;
    private bool _polling;
    private bool _matchChecking;
    private int _maxNotificationId;
    private bool _notificationsInitialized;
    private bool _chatsActive;
    private readonly HashSet<int> _handledMatchIds = new();
    private int _profileVersion;

    public NotificationsViewModel(ApiClient api)
    {
        _api = api;
        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _timer.Tick += async (_, _) => await RefreshUnreadAsync();
        _timer.Start();
        _ = RefreshUnreadAsync();
    }

    public ObservableCollection<NotificationItem> Items { get; } = new();
    public ObservableCollection<FeedTag> ProfileTags { get; } = new();

    public event Action<int>? OpenChatRequested;
    public event Action? SettingsRequested;

    [ObservableProperty]
    private bool _isOpen;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasUnread))]
    private int _unreadCount;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasItems))]
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    private bool _isLoading;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    private string _errorMessage = string.Empty;

    public bool HasUnread => UnreadCount > 0;
    public bool HasItems => Items.Count > 0;
    public bool IsEmpty => !IsLoading && Items.Count == 0;
    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);

    // Мини-профиль откликнувшегося
    [ObservableProperty]
    private bool _isProfileOpen;

    [ObservableProperty]
    private bool _isMatchOpen;

    [ObservableProperty]
    private string _matchSubtitle = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasMatchLeftAvatar))]
    private Bitmap? _matchLeftAvatar;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasMatchRightAvatar))]
    private Bitmap? _matchRightAvatar;

    [ObservableProperty]
    private string _matchLeftInitials = string.Empty;

    [ObservableProperty]
    private string _matchRightInitials = string.Empty;

    public bool HasMatchLeftAvatar => MatchLeftAvatar is not null;
    public bool HasMatchRightAvatar => MatchRightAvatar is not null;

    public int? MatchChatId { get; private set; }
    public int? MatchNotificationId { get; private set; }

    [ObservableProperty]
    private bool _isProfileLoading;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasProfileError))]
    private string _profileError = string.Empty;

    public bool HasProfileError => !string.IsNullOrWhiteSpace(ProfileError);

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ProfileInitials))]
    private string _profileName = string.Empty;

    [ObservableProperty]
    private string _profileSubtitle = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ProfileDescriptionText))]
    private string _profileDescription = string.Empty;

    public string ProfileDescriptionText => string.IsNullOrWhiteSpace(ProfileDescription)
        ? "Пользователь пока ничего не рассказал о себе"
        : ProfileDescription;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasProfileAvatar))]
    private Bitmap? _profileAvatarImage;

    public bool HasProfileAvatar => ProfileAvatarImage is not null;
    public bool HasProfileTags => ProfileTags.Count > 0;

    public string ProfileInitials
    {
        get
        {
            var parts = ProfileName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0) return string.Empty;
            var first = parts[0][0];
            var second = parts.Length > 1
                ? parts[1][0]
                : (parts[0].Length > 1 ? parts[0][1] : ' ');
            return $"{first}{second}".Trim().ToUpperInvariant();
        }
    }

    public void Stop() => _timer.Stop();

    [RelayCommand]
    private async Task Toggle()
    {
        if (IsOpen)
        {
            IsOpen = false;
            return;
        }
        IsOpen = true;
        await LoadAsync();
    }

    [RelayCommand]
    private void Close() => IsOpen = false;

    [RelayCommand]
    private async Task ReadAll()
    {
        foreach (var item in Items.Where(i => i.IsUnread).ToList())
            await MarkReadAsync(item);

        await RefreshUnreadAsync();
    }

    // «Профиль» — мини-профиль того, кто откликнулся
    [RelayCommand]
    private async Task OpenProfile(NotificationItem? item)
    {
        if (item is null || item.QuestionnaireId is not { } questionnaireId || item.ResponseId is not { } responseId)
            return;

        var version = ++_profileVersion;

        ProfileError = string.Empty;
        ProfileName = string.Empty;
        ProfileSubtitle = string.Empty;
        ProfileDescription = string.Empty;
        ProfileTags.Clear();
        OnPropertyChanged(nameof(HasProfileTags));
        ProfileAvatarImage = null;
        IsProfileLoading = true;
        IsProfileOpen = true;

        try
        {
            // Отдельного GET /api/responses/{id} нет — берём список откликов своей анкеты
            var responses = await _api.GetQuestionnaireResponsesAsync(questionnaireId);
            if (version != _profileVersion) return;

            var response = responses.FirstOrDefault(r => r.Id == responseId);
            if (response is null)
            {
                ProfileError = "Отклик не найден";
                return;
            }

            ProfileName = response.CandidateName;
            ProfileSubtitle = FormatSubtitle(response.Group, response.Age);
            ProfileDescription = response.Description ?? string.Empty;

            foreach (var tag in response.Tags ?? Array.Empty<string>())
            {
                if (!string.IsNullOrWhiteSpace(tag))
                    ProfileTags.Add(new FeedTag(tag));
            }
            OnPropertyChanged(nameof(HasProfileTags));

            ProfileAvatarImage = await AvatarLoader.LoadAsync(response.AvatarUrl);
        }
        catch (UnauthorizedAccessException)
        {
            if (version == _profileVersion)
                ProfileError = "Сессия истекла. Войдите заново.";
        }
        catch (Exception)
        {
            if (version == _profileVersion)
                ProfileError = "Не удалось загрузить профиль";
        }
        finally
        {
            if (version == _profileVersion)
                IsProfileLoading = false;
        }
    }

    [RelayCommand]
    private void CloseProfile()
    {
        _profileVersion++;
        IsProfileOpen = false;
    }

    // «Отклик» — сразу принять отклик и открыть созданный чат
    [RelayCommand]
    private async Task AcceptResponse(NotificationItem? item)
    {
        if (item is null || item.ResponseId is not { } responseId) return;

        ErrorMessage = string.Empty;
        try
        {
            var chatId = await _api.AcceptResponseAsync(responseId);

            item.IsUnread = false;
            if (UnreadCount > 0) UnreadCount--;
            IsOpen = false;
            _profileVersion++;
            IsProfileOpen = false;

            OpenChatRequested?.Invoke(chatId);
        }
        catch (UnauthorizedAccessException)
        {
            ErrorMessage = "Сессия истекла. Войдите заново.";
        }
        catch (Exception)
        {
            ErrorMessage = "Не удалось принять отклик. Возможно, он уже обработан.";
        }
    }

    // «✕» — отклонить отклик
    [RelayCommand]
    private async Task DeclineResponse(NotificationItem? item)
    {
        if (item is null || item.ResponseId is not { } responseId) return;

        ErrorMessage = string.Empty;
        try
        {
            await _api.DeclineResponseAsync(responseId);

            item.IsUnread = false;
            if (UnreadCount > 0) UnreadCount--;
        }
        catch (UnauthorizedAccessException)
        {
            ErrorMessage = "Сессия истекла. Войдите заново.";
        }
        catch (Exception)
        {
            ErrorMessage = "Не удалось отклонить отклик. Возможно, он уже обработан.";
        }
    }

    [RelayCommand]
    private async Task OpenChat(NotificationItem? item)
    {
        if (item is null) return;
        await MarkReadAsync(item);
        IsOpen = false;

        if (item.ChatId is { } id)
            OpenChatRequested?.Invoke(id);
    }

    [RelayCommand]
    private void OpenSettings()
    {
        IsOpen = false;
        SettingsRequested?.Invoke();
    }

    private static string FormatSubtitle(string? group, int? age)
    {
        var parts = new List<string>();
        if (!string.IsNullOrWhiteSpace(group)) parts.Add(group!);
        if (age is > 0) parts.Add(FormatAge(age.Value));
        return string.Join(" · ", parts);
    }

    [RelayCommand]
    private void WriteToMatch()
    {
        var chatId = MatchChatId;
        _ = CloseMatchAsync();
        if (chatId is int id)
            OpenChatRequested?.Invoke(id);
    }

    [RelayCommand]
    private void DismissMatch() => _ = CloseMatchAsync();

    private async Task CloseMatchAsync()
    {
        var notificationId = MatchNotificationId;
        MatchNotificationId = null;
        MatchChatId = null;
        IsMatchOpen = false; // запускает обратную анимацию

        if (notificationId is int id && _handledMatchIds.Add(id))
        {
            try
            {
                await _api.MarkNotificationReadAsync(id);
                if (UnreadCount > 0) UnreadCount--;
            }
            catch (UnauthorizedAccessException)
            {
            }
            catch (Exception)
            {
            }
        }
    }

    private async Task ShowMatchAsync(NotificationDto notification)
    {
        var chatId = notification.ChatId!.Value;
        _matchChecking = true;
        try
        {
            var members = await _api.GetChatMembersAsync(chatId);
            var first = members.Count > 0 ? members[0] : null;
            var second = members.Count > 1 ? members[1] : null;

            MatchLeftInitials = Initials(first?.Name);
            MatchRightInitials = Initials(second?.Name);
            MatchLeftAvatar = await AvatarLoader.LoadAsync(first?.AvatarUrl);
            MatchRightAvatar = await AvatarLoader.LoadAsync(second?.AvatarUrl);

            var firstName = first?.Name ?? "Пользователь";
            MatchSubtitle = second is null
                ? $"{firstName}, напишите первым(ой) — чат уже готов."
                : $"{firstName} и {second.Name} хотите в одну команду. Напишите первым(ой)";

            MatchChatId = chatId;
            MatchNotificationId = notification.Id;
            IsMatchOpen = true;
        }
        catch (UnauthorizedAccessException)
        {
        }
        catch (Exception)
        {
        }
        finally
        {
            _matchChecking = false;
        }
    }

    private static string Initials(string? name)
    {
        if (string.IsNullOrWhiteSpace(name)) return string.Empty;
        var parts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var first = parts[0][0];
        var second = parts.Length > 1 ? parts[1][0] : (parts[0].Length > 1 ? parts[0][1] : ' ');
        return $"{first}{second}".Trim().ToUpperInvariant();
    }

    private static string FormatAge(int age)
    {
        var mod10 = age % 10;
        var mod100 = age % 100;
        var word = mod10 == 1 && mod100 != 11
            ? "год"
            : mod10 is >= 2 and <= 4 && (mod100 < 12 || mod100 > 14)
                ? "года"
                : "лет";
        return $"{age} {word}";
    }

    private async Task LoadAsync()
    {
        if (_loading) return;
        _loading = true;
        IsLoading = true;
        ErrorMessage = string.Empty;

        try
        {
            var list = await _api.GetNotificationsAsync();
            Items.Clear();

            var today = DateTime.Today;
            var todayHeaderSet = false;
            var earlierHeaderSet = false;

            foreach (var dto in list.Where(n => NotificationSettingsStore.IsEnabled(n.Kind)))
            {
                var item = new NotificationItem(dto);

                if (item.CreatedAtLocal.Date == today)
                {
                    if (!todayHeaderSet)
                    {
                        item.GroupHeader = "Сегодня";
                        item.ShowGroupHeader = true;
                        todayHeaderSet = true;
                    }
                }
                else if (!earlierHeaderSet)
                {
                    item.GroupHeader = "Ранее";
                    item.ShowGroupHeader = true;
                    earlierHeaderSet = true;
                }

                Items.Add(item);
            }

            UnreadCount = Items.Count(i => i.IsUnread);
        }
        catch (UnauthorizedAccessException)
        {
        }
        catch (Exception)
        {
        }
        finally
        {
            _loading = false;
            IsLoading = false;
            OnPropertyChanged(nameof(HasItems));
            OnPropertyChanged(nameof(IsEmpty));
        }
    }

    // Пользователь сейчас на вкладке «Чаты»: уведомления о сообщениях не показываем и не озвучиваем.
    public async Task SetChatsActiveAsync(bool active)
    {
        _chatsActive = active;
        if (active)
            await RefreshUnreadAsync();
    }

    // Переключатели уведомлений в настройках изменились — сразу пересчитываем счётчик и звук.
    public async Task RefreshAfterSettingsChangedAsync() => await RefreshUnreadAsync();

    private async Task RefreshUnreadAsync()
    {
        if (_polling) return;
        _polling = true;

        try
        {
            var list = await _api.GetNotificationsAsync();
            var maxId = list.Count == 0 ? 0 : list.Max(n => n.Id);

            // Отключённые в настройках уведомления (и сообщения, пока открыты «Чаты»)
            // сразу помечаем прочитанными — не показываем и не озвучиваем.
            var suppressedReadIds = new HashSet<int>();
            foreach (var n in list.Where(n => !n.IsRead
                         && (!NotificationSettingsStore.IsEnabled(n.Kind) || (_chatsActive && n.Kind == "message"))))
            {
                try
                {
                    await _api.MarkNotificationReadAsync(n.Id);
                    suppressedReadIds.Add(n.Id);
                }
                catch (UnauthorizedAccessException)
                {
                }
                catch (Exception)
                {
                }
            }

            if (suppressedReadIds.Count > 0)
            {
                foreach (var item in Items.Where(i => i.IsUnread && suppressedReadIds.Contains(i.Id)))
                    item.IsUnread = false;
            }

            var hasNew = _notificationsInitialized && list.Any(n =>
                n.Id > _maxNotificationId
                && NotificationSettingsStore.IsEnabled(n.Kind)
                && !(_chatsActive && n.Kind == "message"));
            if (hasNew)
                NotificationSound.Play();

            _maxNotificationId = maxId;
            _notificationsInitialized = true;
            UnreadCount = list.Count(n => !n.IsRead && !suppressedReadIds.Contains(n.Id)
                                          && NotificationSettingsStore.IsEnabled(n.Kind));

            if (!IsMatchOpen && !_matchChecking)
            {
                var match = list
                    .Where(n => n.Kind == "match" && !n.IsRead && n.ChatId.HasValue)
                    .Where(n => NotificationSettingsStore.IsEnabled(n.Kind))
                    .Where(n => !_handledMatchIds.Contains(n.Id))
                    .OrderByDescending(n => n.Id)
                    .FirstOrDefault();

                if (match is not null)
                    await ShowMatchAsync(match);
            }
        }
        catch (UnauthorizedAccessException)
        {
        }
        catch (Exception)
        {
        }
        finally
        {
            _polling = false;
        }
    }

    private async Task<bool> MarkReadAsync(NotificationItem item)
    {
        if (!item.IsUnread) return true;

        try
        {
            await _api.MarkNotificationReadAsync(item.Id);
            item.IsUnread = false;
            if (UnreadCount > 0) UnreadCount--;
            return true;
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }
        catch (Exception)
        {
            return false;
        }
    }
}