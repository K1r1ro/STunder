using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Avalonia.Media.Imaging;
using STunder.Client.Services;
using STunder.Shared;

namespace STunder.Client.ViewModels;

// Тег анкеты для отображения в карточке
public sealed record FeedTag(string Name);

// Экран «Анкеты»: грузит ленту с GET /api/feed и листает карточки
public partial class FeedViewModel : ObservableObject
{
    private readonly ApiClient _api;

    // Карточки, пришедшие с сервера, и индекс текущей
    private IReadOnlyList<FeedCardDto> _cards = new List<FeedCardDto>();
    private int _index;
    private bool _refreshing;

    public FeedViewModel(ApiClient api)
    {
        _api = api;
        _ = LoadAsync();
    }

    public ObservableCollection<FeedTag> Tags { get; } = new();

    // Запрос ленты
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    private bool _isLoading;

    // Текст ошибки, null
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    private string? _errorMessage;

    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);

    // Ели анкета есть true, нету ну нету
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    private bool _hasCard;

    [ObservableProperty] private string _authorName = string.Empty;
    [ObservableProperty] private string _authorGroup = string.Empty;
    [ObservableProperty] private string _title = string.Empty;
    [ObservableProperty] private string _description = string.Empty;
    [ObservableProperty] private string _deadlineLine = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasEvent))]
    private string _eventLine = string.Empty;
    public bool HasEvent => !string.IsNullOrWhiteSpace(EventLine);

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasAuthorAvatar))]
    private Bitmap? _authorAvatarImage;

    public bool HasAuthorAvatar => AuthorAvatarImage is not null;

    private async Task LoadAuthorAvatarAsync(int index, string? url)
    {
        var image = await AvatarLoader.LoadAsync(url);
        if (_index == index) AuthorAvatarImage = image;
    }
    [ObservableProperty] private bool _canGoBack;

    // Пустое состояние
    public bool IsEmpty => !IsLoading && !HasError && !HasCard;

    // Кнопка "Повторить" на экране ошибки.
    [RelayCommand]
    private async Task Retry() => await LoadAsync();

    // Загрузка ленты
    private async Task LoadAsync()
    {
        IsLoading = true;
        ErrorMessage = null;
        CanGoBack = false;
        try
        {
            _cards = await _api.GetFeedAsync();
            _index = 0;
            ShowCurrent();
        }
        catch (UnauthorizedAccessException)
        {
            // 401 - токен истёк
            _cards = Array.Empty<FeedCardDto>();
            _index = 0;
            ShowCurrent();
            ErrorMessage = "Сессия истекла. Войдите заново.";
        }
        catch (Exception)
        {
            // Нет сети, сервер недоступен, 5xx и т.п.
            _cards = Array.Empty<FeedCardDto>();
            _index = 0;
            ShowCurrent();
            ErrorMessage = "Не удалось загрузить анкеты. Проверьте подключение.";
        }
        finally
        {
            IsLoading = false;
        }
    }

    public async Task RefreshAsync()
    {
        if (_refreshing || IsLoading) return;
        _refreshing = true;
        try
        {
            var cards = await _api.GetFeedAsync();
            if (SameCards(cards, _cards)) return;

            var currentId = HasCard && _index >= 0 && _index < _cards.Count
                ? _cards[_index].QuestionnaireId
                : (int?)null;

            _cards = cards;

            if (currentId is int id)
            {
                var newIndex = -1;
                for (var i = 0; i < cards.Count; i++)
                {
                    if (cards[i].QuestionnaireId == id) { newIndex = i; break; }
                }

                if (newIndex >= 0)
                {
                    _index = newIndex;
                    ShowCurrent();
                    return;
                }
            }

            _index = 0;
            CanGoBack = false;
            ErrorMessage = null;
            ShowCurrent();
        }
        catch (UnauthorizedAccessException)
        {
        }
        catch (Exception)
        {
        }
        finally
        {
            _refreshing = false;
        }
    }

    private static bool SameCards(IReadOnlyList<FeedCardDto> a, IReadOnlyList<FeedCardDto> b)
    {
        if (a.Count != b.Count) return false;
        for (var i = 0; i < a.Count; i++)
        {
            var x = a[i];
            var y = b[i];
            if (x.QuestionnaireId != y.QuestionnaireId
                || x.Title != y.Title
                || x.Description != y.Description
                || x.AuthorName != y.AuthorName
                || x.AuthorGroup != y.AuthorGroup
                || x.Deadline != y.Deadline
                || x.EventName != y.EventName
                || x.AuthorAvatarUrl != y.AuthorAvatarUrl
                || !x.Tags.SequenceEqual(y.Tags))
                return false;
        }
        return true;
    }

    // карточка по _index или пустое состояние.
    private void ShowCurrent()
    {
        if (_index < 0 || _index >= _cards.Count)
        {
            HasCard = false;
            Tags.Clear();
            AuthorName = AuthorGroup = Title = Description = DeadlineLine = EventLine = string.Empty;
            AuthorAvatarImage = null;
            return;
        }

        var c = _cards[_index];
        AuthorName = c.AuthorName;
        AuthorGroup = c.AuthorGroup;
        Title = c.Title;
        Description = c.Description;
        DeadlineLine = c.Deadline is { } d
            ? $"Срок набора: {d:dd.MM.yyyy}"
            : "Срок набора не указан";
            EventLine=c.EventName ?? string.Empty;
            AuthorAvatarImage = null;
            _ = LoadAuthorAvatarAsync(_index, c.AuthorAvatarUrl);

        Tags.Clear();
        foreach (var t in c.Tags)
            Tags.Add(new FeedTag(t));

        HasCard = true;
    }

    private void Next(bool canGoBack = false)
    {
        if (!HasCard) return;
        _index++;
        CanGoBack = canGoBack;
        ShowCurrent();
    }

    // "Откликнуться"
    [RelayCommand]
    private async Task Respond() => await DecideAsync("like");

    // "Скип"
    [RelayCommand]
    private async Task Skip() => await DecideAsync("skip");

    private async Task DecideAsync(string decision)
    {
        if (!HasCard || _index < 0 || _index >= _cards.Count) return;

        var id = _cards[_index].QuestionnaireId;
        try
        {
            await _api.SendFeedDecisionAsync(id, decision);
            Next(canGoBack: decision == "skip");
        }
        catch (UnauthorizedAccessException)
        {
            CanGoBack = false;
            HasCard = false;
            ErrorMessage = "Сессия истекла. Войдите заново.";
        }
        catch (Exception)
        {
            CanGoBack = false;
            HasCard = false;
            ErrorMessage = "Не удалось отправить решение. Проверьте подключение.";
        }
    }

    // Вернуться назад на последнюю карточку
    [RelayCommand]
    private void Back()
    {
        if (!CanGoBack || _cards.Count == 0) return;

        if (_index >= _cards.Count)
            _index = _cards.Count - 1;
        else if (_index > 0)
            _index--;

        CanGoBack = false;
        ShowCurrent();
    }
}