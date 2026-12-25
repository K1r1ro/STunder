using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using STunder.Client.Services;
using STunder.Shared;

namespace STunder.Client.ViewModels;

// Навык в правой панели чата
public sealed record ChatSkill(string Name);

// Участник группового чата
public partial class ChatParticipant : ObservableObject
{
    public ChatParticipant(string name, string subtitle, string role, string? avatarUrl = null, int avatarIndex = 0)
    {
        Name = name;
        Subtitle = subtitle;
        Role = role;
        Initials = ChatText.Initials(name);
        AvatarBrush = ChatItem.MakeAvatarBrush(avatarIndex);
        _ = LoadAvatarAsync(avatarUrl);
    }

    public string Name { get; }
    public string Subtitle { get; }
    public string Role { get; }
    public string Initials { get; }
    public IBrush AvatarBrush { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasAvatarImage))]
    private Bitmap? _avatarImage;

    public bool HasAvatarImage => AvatarImage is not null;

    private async Task LoadAvatarAsync(string? url)
    {
        if (string.IsNullOrWhiteSpace(url)) return;
        AvatarImage = await AvatarLoader.LoadAsync(url);
    }
}

// Сообщение в открытом чате
public sealed record ChatMessage(int Id, string Text, string Time, bool IsMine, string SenderName, bool ShowSender);

// Вспомогательные функции для чатов
internal static class ChatText
{
    // Инициалы для аватара
    public static string Initials(string name)
    {
        var parts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0) return "?";
        if (parts.Length == 1) return parts[0][..1].ToUpperInvariant();
        return (parts[0][..1] + parts[1][..1]).ToUpperInvariant();
    }

    // Время последнего сообщения в списке чатов
    public static string FormatListTime(DateTime? utc)
    {
        if (utc is null) return string.Empty;
        var local = utc.Value.ToLocalTime();
        var now = DateTime.Now;
        if (local.Date == now.Date) return local.ToString("HH:mm");
        if (local.Date == now.Date.AddDays(-1)) return "вчера";
        return local.ToString("dd.MM");
    }

    // Превью последнего сообщения в списке чатов
    public static string BuildPreview(ChatDto dto, string currentUserName)
    {
        if (string.IsNullOrWhiteSpace(dto.LastMessageText)) return "Нет сообщений";
        var mine = !string.IsNullOrWhiteSpace(dto.LastMessageSenderName)
                   && string.Equals(dto.LastMessageSenderName, currentUserName, StringComparison.OrdinalIgnoreCase);
        return (mine ? "Вы: " : string.Empty) + dto.LastMessageText;
    }
}

// Строка списка чатов
public partial class ChatItem : ObservableObject
{
    // Палитра градиентов для аватаров
    private static readonly (string From, string To)[] AvatarPalette =
    {
        ("#8B5CF6", "#5B21B6"),
        ("#6366F1", "#4338CA"),
        ("#A855F7", "#7C3AED"),
        ("#EC4899", "#8B5CF6"),
        ("#22D3EE", "#4F46E5")
    };

    public ChatItem(ChatDto dto, int avatarIndex, string currentUserName)
    {
        Id = dto.Id;
        Type = dto.Type;
        Name = dto.Title;
        Preview = ChatText.BuildPreview(dto, currentUserName);
        Time = ChatText.FormatListTime(dto.LastMessageAt);
        Unread = 0;
        IsGroup = dto.Type == "group";
        IsOnline = dto.IsOnline;
        AvatarUrl = dto.AvatarUrl;
        AvatarBrush = MakeAvatarBrush(avatarIndex);
        Initials = ChatText.Initials(Name);
        _ = LoadAvatarAsync();
    }

        public int Id { get; }
    public string Type { get; }
    public string Name { get; }
    public string Initials { get; }
    public IBrush AvatarBrush { get; }
    public bool IsGroup { get; }
    public string? AvatarUrl { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasAvatarImage))]
    private Bitmap? _avatarImage;

    public bool HasAvatarImage => AvatarImage is not null;

    private async Task LoadAvatarAsync()
    {
        if (string.IsNullOrWhiteSpace(AvatarUrl)) return;
        AvatarImage = await AvatarLoader.LoadAsync(AvatarUrl);
    }

    [ObservableProperty] private string _groupLine = string.Empty;
    [ObservableProperty] private string _genderLine = string.Empty;
    [ObservableProperty] private string _about = string.Empty;
    [ObservableProperty] private string _groupAbout = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSkills))]
    private IReadOnlyList<ChatSkill> _skills = Array.Empty<ChatSkill>();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StatusLine))]
    private IReadOnlyList<ChatParticipant> _participants = Array.Empty<ChatParticipant>();

    public bool HasSkills => Skills.Count > 0;

    // Правач панель по GET /api/chats/{id}/members.
    public void ApplyMembers(IReadOnlyList<ChatMemberDto> members, long currentJournalId)
    {
        if (IsGroup)
        {
            Participants = members
                .Select((m, i) => new ChatParticipant(m.Name, m.Group ?? string.Empty, "Участник", m.AvatarUrl, i))
                .ToList();
            return;
        }

        var other = members.FirstOrDefault(m => m.JournalId != currentJournalId) ?? members.FirstOrDefault();
        if (other is null) return;

        GroupLine = other.Group ?? string.Empty;
        GenderLine = other.Gender switch
        {
            1 => "Пол: Мужской",
            2 => "Пол: Женский",
            _ => string.Empty
        };
        About = other.Description ?? string.Empty;
        Skills = other.Tags.Select(t => new ChatSkill(t)).ToList();
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StatusLine))]
    private bool _isOnline;

    public string StatusLine => IsGroup
        ? (Participants.Count > 0 ? $"{Participants.Count} участников" : "Групповой чат") : IsOnline ? "в сети" : "не в сети";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasUnread))]
    private int _unread;

    [ObservableProperty]
    private string _preview;

    [ObservableProperty]
    private string _time;

    [ObservableProperty]
    private bool _isSelected;

    public bool HasUnread => Unread > 0;

    // Обновить данные из свежего ответа /api/chats.
    public void UpdateFrom(ChatDto dto, string currentUserName)
    {
        Preview = ChatText.BuildPreview(dto, currentUserName);
        Time = ChatText.FormatListTime(dto.LastMessageAt);
        IsOnline = dto.IsOnline;
    }

    internal static IBrush MakeAvatarBrush(int index)
    {
        var (from, to) = AvatarPalette[Math.Abs(index) % AvatarPalette.Length];
        return new LinearGradientBrush
        {
            StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
            EndPoint = new RelativePoint(1, 1, RelativeUnit.Relative),
            GradientStops =
            {
                new GradientStop(Color.Parse(from), 0),
                new GradientStop(Color.Parse(to), 1)
            }
        };
    }
}

// Экран "Чаты" (список, история, отправка).
public partial class ChatsViewModel : ObservableObject
{
    private readonly ApiClient _api;
    private readonly long _currentJournalId;
    private readonly string _currentUserName;
    private readonly DispatcherTimer _timer;
    private bool _sending;
    private bool _polling;
    private int _lastMessageId;
    private int _avatarSeed;

    public ChatsViewModel(ApiClient api, UserProfileDto user)
    {
        _api = api;
        _currentJournalId = user.JournalId;
        _currentUserName = $"{user.FirstName} {user.LastName}".Trim();

        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _timer.Tick += async (_, _) => await PollAsync();
        _timer.Start();

        _ = InitializeAsync();
    }

    public ObservableCollection<ChatItem> Chats { get; } = new();
    public ObservableCollection<ChatItem> FilteredChats { get; } = new();
    public ObservableCollection<ChatMessage> Messages { get; } = new();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsGroupChat))]
    [NotifyPropertyChangedFor(nameof(IsDirectChat))]
    [NotifyPropertyChangedFor(nameof(HasSelectedChat))]
    private ChatItem? _selectedChat;
    

    [ObservableProperty]
    private string _draftMessage = string.Empty;

    [ObservableProperty]
    private string _searchText = string.Empty;

    public bool IsGroupChat => SelectedChat?.IsGroup == true;
    public bool IsDirectChat => SelectedChat is not null && !SelectedChat.IsGroup;
    public bool HasMessages => Messages.Count > 0;
    public bool IsEmptyMessages => Messages.Count == 0;
    public bool IsEmptyFilter => FilteredChats.Count == 0;
    public bool HasChats => Chats.Count > 0;
    public bool HasSelectedChat => SelectedChat is not null;
    public string EmptyTitle => HasChats ? "Пока ни одного сообщения" : "Чатов пока нет";
    public string EmptySubtitle => HasChats ? "Напишите первым — это отличный способ начать" : "Чаты появятся после взаимного отклика на анкету";

    partial void OnSearchTextChanged(string value) => ApplyFilter();

    // Остановить опрос при выходе из аккаунта
    public void Stop() => _timer.Stop();

    public async Task OpenChatAsync(int chatId)
    {
        var chat = Chats.FirstOrDefault(c => c.Id == chatId);
        if (chat is null)
        {
            await RefreshChatsAsync();
            chat = Chats.FirstOrDefault(c => c.Id == chatId);
        }
        if (chat is not null)
            await SelectChatAsync(chat);
    }

    private async Task InitializeAsync()
    {
        await RefreshChatsAsync();
        if (SelectedChat is null && Chats.Count > 0)
            await SelectChatAsync(Chats[0]);
    }

    private async Task PollAsync()
    {
        if (_polling) return;
        _polling = true;
        try
        {
            await RefreshChatsAsync();
            if (SelectedChat is not null)
                await LoadMessagesAsync(SelectedChat, reset: false);
        }
        finally
        {
            _polling = false;
        }
    }

    private async Task RefreshChatsAsync()
    {
        try
        {
            var dtos = await _api.GetChatsAsync();
            var existing = Chats.ToDictionary(c => c.Id);
            var ordered = new List<ChatItem>(dtos.Count);

            foreach (var dto in dtos)
            {
                if (!existing.TryGetValue(dto.Id, out var item))
                    item = new ChatItem(dto, _avatarSeed++, _currentUserName);
                else
                    item.UpdateFrom(dto, _currentUserName);

                ordered.Add(item);
            }

            Chats.Clear();
            foreach (var item in ordered)
                Chats.Add(item);

            if (SelectedChat is not null && !ordered.Contains(SelectedChat))
            {
                SelectedChat.IsSelected = false;
                SelectedChat = null;
                Messages.Clear();
                OnPropertyChanged(nameof(HasMessages));
                OnPropertyChanged(nameof(IsEmptyMessages));
            }

            ApplyFilter();

            OnPropertyChanged(nameof(HasChats));
            OnPropertyChanged(nameof(EmptyTitle));
            OnPropertyChanged(nameof(EmptySubtitle));
        }
        catch (UnauthorizedAccessException)
        {
            // Токен истёк — сценарий выхода обрабатывается выше.
        }
        catch (Exception)
        {
            // Нет связи — оставляем текущий список как есть.
        }
    }

    private void ApplyFilter()
    {
        FilteredChats.Clear();
        foreach (var chat in Chats)
        {
            if (string.IsNullOrWhiteSpace(SearchText)
                || chat.Name.Contains(SearchText, StringComparison.OrdinalIgnoreCase)
                || chat.Preview.Contains(SearchText, StringComparison.OrdinalIgnoreCase))
            {
                FilteredChats.Add(chat);
            }
        }

        OnPropertyChanged(nameof(IsEmptyFilter));
    }

    private async Task LoadMembersAsync(ChatItem chat)
    {
        try
        {
            var members = await _api.GetChatMembersAsync(chat.Id);
            if (!ReferenceEquals(SelectedChat, chat)) return;
            chat.ApplyMembers(members, _currentJournalId);
        }
        catch (UnauthorizedAccessException)
        {
        }
        catch (Exception)
        {
        }
    }

    [RelayCommand]
    private async Task SelectChat(ChatItem? chat)
    {
        if (chat is null) return;
        await SelectChatAsync(chat);
    }

    private async Task SelectChatAsync(ChatItem chat)
    {
        if (ReferenceEquals(chat, SelectedChat) && Messages.Count > 0) return;

        if (SelectedChat is not null)
            SelectedChat.IsSelected = false;

        chat.IsSelected = true;
        SelectedChat = chat;
        chat.Unread = 0;
        DraftMessage = string.Empty;

        Messages.Clear();
        _lastMessageId = 0;
        OnPropertyChanged(nameof(HasMessages));
        OnPropertyChanged(nameof(IsEmptyMessages));

        await LoadMessagesAsync(chat, reset: true);
        await LoadMembersAsync(chat);
    }

    private async Task LoadMessagesAsync(ChatItem chat, bool reset)
    {
        try
        {
            var dtos = await _api.GetMessagesAsync(chat.Id);
            if (!ReferenceEquals(SelectedChat, chat)) return;

            if (reset)
            {
                Messages.Clear();
                _lastMessageId = 0;
            }

            foreach (var dto in dtos)
            {
                if (dto.Id <= _lastMessageId) continue;
                _lastMessageId = dto.Id;
                Messages.Add(ToMessage(dto, chat.IsGroup));
            }

            OnPropertyChanged(nameof(HasMessages));
            OnPropertyChanged(nameof(IsEmptyMessages));
        }
        catch (UnauthorizedAccessException)
        {
        }
        catch (Exception)
        {
        }
    }

    private ChatMessage ToMessage(MessageDto dto, bool isGroup)
    {
        var isMine = dto.SenderJournalId == _currentJournalId;
        return new(
            dto.Id,
            dto.Text,
            dto.SentAt.ToLocalTime().ToString("HH:mm"),
            isMine,
            dto.SenderName,
            isGroup && !isMine);
    }

    [RelayCommand]
    private async Task SendMessage()
    {
        var chat = SelectedChat;
        var text = DraftMessage?.Trim();
        if (chat is null || string.IsNullOrEmpty(text) || _sending) return;

        _sending = true;
        try
        {
            var dto = await _api.SendMessageAsync(chat.Id, text);
            DraftMessage = string.Empty;

            if (ReferenceEquals(SelectedChat, chat) && dto.Id > _lastMessageId)
            {
                _lastMessageId = dto.Id;
                Messages.Add(ToMessage(dto, chat.IsGroup));
                OnPropertyChanged(nameof(HasMessages));
                OnPropertyChanged(nameof(IsEmptyMessages));
            }

            chat.Preview = "Вы: " + text;
            chat.Time = dto.SentAt.ToLocalTime().ToString("HH:mm");
        }
        catch (UnauthorizedAccessException)
        {
        }
        catch (Exception)
        {
        }
        finally
        {
            _sending = false;
        }
    }

    // Заглушки кнопок правой панели
    [RelayCommand]
    private void Report()
    {
    }

    [RelayCommand]
    private void Block()
    {
    }

    [RelayCommand]
    private void LeaveGroup()
    {
    }
}