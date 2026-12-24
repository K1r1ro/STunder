using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using STunder.Client.Services;
using STunder.Shared;

namespace STunder.Client.ViewModels;

// Анкета пользователя из GET /api/questionnaires/my.
public sealed record MyQuestionnaire(
    int Id,
    string Title,
    string? Description,
    DateOnly? Deadline,
    string? EventName,
    IReadOnlyList<string> Tags,
    string Status,
    int ResponsesCount)
{
    public string StatusText => Status == "closed" ? "Закрыта" : "Открыта";
    public string Responses => FormatResponses(ResponsesCount);

    private static string FormatResponses(int count)
    {
        if (count == 0) return "Нет откликов";
        var mod10 = count % 10;
        var mod100 = count % 100;
        if (mod10 == 1 && mod100 != 11) return $"{count} отклик";
        if (mod10 is >= 2 and <= 4 && (mod100 < 12 || mod100 > 14)) return $"{count} отклика";
        return $"{count} откликов";
    }
}

// Экран "Профиль": карточка пользователя, свои анкеты и модалка создания/редактирования.
public partial class ProfileViewModel : ObservableObject
{
    private const int MaxTitleLength = 80;
    private const int MaxDescriptionLength = 2000;
    private const int MaxEventNameLength = 100;
    private const int MaxTagLength = 50;

    private static readonly CultureInfo RuCulture = CultureInfo.GetCultureInfo("ru-RU");

    private readonly ApiClient _api;
    private List<string> _allTags = new();
    private int _editingId;
    private bool _isDeleting;
    private bool _questionnairesLoading;

    public ProfileViewModel(ApiClient api, UserProfileDto user)
    {
        _api = api;
        User = user;
        _ = LoadAvatarAsync();
        _ = RefreshQuestionnairesAsync();
        _ = LoadAllTagsAsync();

        // Теги профиля из БД
        foreach (var tag in user.Tags ?? Array.Empty<string>())
        {
            if (!string.IsNullOrWhiteSpace(tag)) Tags.Add(new FeedTag(tag));
        }

        _=LoadMatchesAsync();
    }

    public UserProfileDto User { get; private set; }

    // Событие пользователь нажал "Выйти"
    public event Action? LogoutRequested;

    // ФИО одной
    public string FullName => string.Join(" ",
        new[] { User.LastName, User.FirstName, User.MiddleName }
            .Where(p => !string.IsNullOrWhiteSpace(p)));

    // Если авы нет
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

    // Группа и филиал через точку
    public string GroupLine => string.Join(" · ",
        new[] { User.Group, User.Branch }
            .Where(p => !string.IsNullOrWhiteSpace(p)));

    // Возраст и поток
    public string AgeLine => User.Age is > 0 ? $"Возраст: {User.Age}" : string.Empty;
    public string CohortLine => string.IsNullOrWhiteSpace(User.Cohort) ? string.Empty : $"Поток: {User.Cohort}";

    // Ссылка на аватар?
    public bool HasAvatarUrl => !string.IsNullOrWhiteSpace(User.AvatarUrl);

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasAvatarImage))]
    private Bitmap? _avatarImage;

    public bool HasAvatarImage => AvatarImage is not null;

    private async Task LoadAvatarAsync()
    {
        AvatarImage = await AvatarLoader.LoadAsync(User.AvatarUrl);
    }

    // "О себе" из бд
    public string AboutText => string.IsNullOrWhiteSpace(User.Description) ? "Пока не заполнено" : User.Description!;
    // Применить обновлённый профиль после сохранения
    public void ApplyProfile(UserProfileDto profile)
    {
        User = profile;

        Tags.Clear();
        foreach (var tag in profile.Tags ?? Array.Empty<string>())
        {
            if (!string.IsNullOrWhiteSpace(tag))
                Tags.Add(new FeedTag(tag));
        }

        OnPropertyChanged(nameof(User));
        OnPropertyChanged(nameof(FullName));
        OnPropertyChanged(nameof(Initials));
        OnPropertyChanged(nameof(GroupLine));
        OnPropertyChanged(nameof(AgeLine));
        OnPropertyChanged(nameof(CohortLine));
        OnPropertyChanged(nameof(HasAvatarUrl));
        OnPropertyChanged(nameof(AboutText));
        OnPropertyChanged(nameof(PreviewGroup));
    }

    // Теги профиля и список анкет
    public ObservableCollection<FeedTag> Tags { get; } = new();
    public ObservableCollection<MyQuestionnaire> Questionnaires { get; } = new();

    public bool HasQuestionnaires => Questionnaires.Count > 0;
    public bool IsEmptyQuestionnaires => !HasQuestionnaires;

    // Статистика: отклики считаем по реальным анкетам, мэтчи пока заглушка
    public int ResponsesCount => Questionnaires.Sum(q => q.ResponsesCount);
    [ObservableProperty]
    private int _matchesCount;

    public async Task LoadMatchesAsync()
    {
        try
        {
            var chats = await _api.GetChatsAsync();
            MatchesCount = chats.Count(c => c.Type == "personal");
        }
        catch (UnauthorizedAccessException)
        {
        }
        catch (Exception)
        {
        }
    }
    public int QuestionnairesCount => Questionnaires.Count;

    // "Открыть настройки"
    public event Action? SettingsRequested;
    [RelayCommand]
    private void OpenSettings() => SettingsRequested?.Invoke();

    // "Создать анкету" — открыть модалку в режиме создания
    [RelayCommand]
    private void CreateQuestionnaire() => OpenEditor(null);

    // "Редактировать" — открыть модалку с данными анкеты
    [RelayCommand]
    private void EditQuestionnaire(MyQuestionnaire? item)
    {
        if (item is not null) OpenEditor(item);
    }

    public void OpenQuestionnaireById(int id)
    {
        var item = Questionnaires.FirstOrDefault(q => q.Id == id);
        if (item is not null) EditQuestionnaire(item);
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasQuestionnaireError))]
    private string _questionnaireError = string.Empty;

    public bool HasQuestionnaireError => !string.IsNullOrWhiteSpace(QuestionnaireError);

    [RelayCommand]
    private async Task DeleteQuestionnaire(MyQuestionnaire? item)
    {
        if (item is null || _isDeleting) return;

        _isDeleting = true;
        QuestionnaireError = string.Empty;
        try
        {
            await _api.DeleteQuestionnaireAsync(item.Id);

            Questionnaires.Remove(item);
            if (IsEditorOpen && _editingId == item.Id)
                IsEditorOpen = false;
            NotifyQuestionnairesChanged();
        }
        catch (UnauthorizedAccessException)
        {
            QuestionnaireError = "Сессия истекла. Войдите заново.";
        }
        catch (Exception ex)
        {
            QuestionnaireError = ExtractError(ex);
        }
        finally
        {
            _isDeleting = false;
        }
    }

    // "Выйти" App чистит токен и показывает вход
    [RelayCommand]
    private void Logout() => LogoutRequested?.Invoke();

    // Загрузка анкет и тегов

    public async Task RefreshQuestionnairesAsync()
    {
        if (_questionnairesLoading || IsEditorOpen) return;
        _questionnairesLoading = true;
        try
        {
            var list = await _api.GetMyQuestionnairesAsync();
            var items = list.Select(ToItem).ToList();
            if (SameQuestionnaires(Questionnaires, items)) return;

            Questionnaires.Clear();
            foreach (var item in items)
                Questionnaires.Add(item);
            NotifyQuestionnairesChanged();
        }
        catch (UnauthorizedAccessException)
        {
        }
        catch (Exception)
        {
        }
        finally
        {
            _questionnairesLoading = false;
        }
    }

    private static bool SameQuestionnaires(IReadOnlyList<MyQuestionnaire> a, IReadOnlyList<MyQuestionnaire> b)
    {
        if (a.Count != b.Count) return false;
        for (var i = 0; i < a.Count; i++)
        {
            var x = a[i];
            var y = b[i];
            if (x.Id != y.Id
                || x.Title != y.Title
                || x.Description != y.Description
                || x.Deadline != y.Deadline
                || x.EventName != y.EventName
                || x.Status != y.Status
                || x.ResponsesCount != y.ResponsesCount
                || !x.Tags.SequenceEqual(y.Tags))
                return false;
        }
        return true;
    }

    private async Task LoadAllTagsAsync()
    {
        try
        {
            var tags = await _api.GetTagsAsync();
            _allTags = tags
                .Where(t => !string.IsNullOrWhiteSpace(t))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            RefreshTagSuggestions();
        }
        catch (UnauthorizedAccessException)
        {
        }
        catch (Exception)
        {
        }
    }

    private static MyQuestionnaire ToItem(QuestionnaireDto q) => new(
        q.Id, q.Title, q.Description, q.Deadline, q.EventName, q.Tags, q.Status, q.ResponsesCount);

    private void NotifyQuestionnairesChanged()
    {
        OnPropertyChanged(nameof(HasQuestionnaires));
        OnPropertyChanged(nameof(IsEmptyQuestionnaires));
        OnPropertyChanged(nameof(QuestionnairesCount));
        OnPropertyChanged(nameof(ResponsesCount));
    }

    // Модалка создания/редактирования

    [ObservableProperty]
    private bool _isEditorOpen;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EditorHeaderTitle))]
    [NotifyPropertyChangedFor(nameof(EditorSubtitle))]
    [NotifyPropertyChangedFor(nameof(EditorSaveText))]
    [NotifyPropertyChangedFor(nameof(EditorPreviewHint))]
    private bool _isEditing;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EditorTitleCounter))]
    [NotifyPropertyChangedFor(nameof(PreviewTitle))]
    [NotifyPropertyChangedFor(nameof(CanSave))]
    private string _editorTitle = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EditorDescriptionCounter))]
    [NotifyPropertyChangedFor(nameof(PreviewDescription))]
    [NotifyPropertyChangedFor(nameof(CanSave))]
    private string _editorDescription = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PreviewEvent))]
    [NotifyPropertyChangedFor(nameof(HasPreviewEvent))]
    private string _editorEventName = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PreviewDeadline))]
    [NotifyPropertyChangedFor(nameof(HasPreviewDeadline))]
    private DateTime? _editorDeadline;

    [ObservableProperty]
    private bool _editorStatusOpen = true;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasEditorError))]
    private string _editorError = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanSave))]
    private bool _isSaving;

    [ObservableProperty]
    private string _newEditorTag = string.Empty;

    public ObservableCollection<FeedTag> EditorTags { get; } = new();
    public ObservableCollection<FeedTag> TagSuggestions { get; } = new();

    public string EditorHeaderTitle => IsEditing ? "Редактирование анкеты" : "Создание анкеты";
    public string EditorSubtitle => IsEditing
        ? "Измените поля — изменения появятся в ленте после сохранения"
        : "Заполните поля — анкета появится в ленте после публикации";
    public string EditorSaveText => IsEditing ? "Сохранить изменения" : "Сохранить анкету";
    public string EditorPreviewHint => IsEditing
        ? "После сохранения изменения появятся в ленте."
        : "После публикации анкета появится в ленте.";

    public string EditorTitleCounter => $"{EditorTitle?.Length ?? 0} / {MaxTitleLength}";
    public string EditorDescriptionCounter => $"{EditorDescription?.Length ?? 0} / 2 000";

    public string PreviewTitle => string.IsNullOrWhiteSpace(EditorTitle)
        ? "Название анкеты" : EditorTitle.Trim();
    public string PreviewDescription => string.IsNullOrWhiteSpace(EditorDescription)
        ? "Описание появится здесь" : EditorDescription.Trim();
    public string PreviewDeadline => EditorDeadline is { } d
        ? $"Срок набора: {d.ToString("d MMMM yyyy", RuCulture)}"
        : string.Empty;
    public bool HasPreviewDeadline => EditorDeadline is not null;
    public string PreviewEvent => EditorEventName?.Trim() ?? string.Empty;
    public bool HasPreviewEvent => !string.IsNullOrWhiteSpace(EditorEventName);
    public string PreviewGroup => User.Group ?? string.Empty;

    public bool HasEditorTags => EditorTags.Count > 0;
    public bool HasTagSuggestions => TagSuggestions.Count > 0;
    public bool HasEditorError => !string.IsNullOrWhiteSpace(EditorError);

    public bool CanSave => !IsSaving
        && !string.IsNullOrWhiteSpace(EditorTitle)
        && !string.IsNullOrWhiteSpace(EditorDescription)
        && EditorTags.Count > 0;

    private void OpenEditor(MyQuestionnaire? item)
    {
        _editingId = item?.Id ?? 0;
        IsEditing = item is not null;
        EditorError = string.Empty;
        EditorTitle = item?.Title ?? string.Empty;
        EditorDescription = item?.Description ?? string.Empty;
        EditorDeadline = item?.Deadline is { } d ? d.ToDateTime(TimeOnly.MinValue) : null;
        EditorEventName = item?.EventName ?? string.Empty;
        EditorStatusOpen = item is null || item.Status != "closed";
        NewEditorTag = string.Empty;

        EditorTags.Clear();
        if (item is not null)
        {
            foreach (var tag in item.Tags)
                EditorTags.Add(new FeedTag(tag));
        }

        RefreshTagSuggestions();
        NotifyEditorChanged();
        IsEditorOpen = true;
    }

    private void NotifyEditorChanged()
    {
        OnPropertyChanged(nameof(EditorHeaderTitle));
        OnPropertyChanged(nameof(EditorSubtitle));
        OnPropertyChanged(nameof(EditorSaveText));
        OnPropertyChanged(nameof(EditorPreviewHint));
        OnPropertyChanged(nameof(EditorTitleCounter));
        OnPropertyChanged(nameof(EditorDescriptionCounter));
        OnPropertyChanged(nameof(PreviewTitle));
        OnPropertyChanged(nameof(PreviewDescription));
        OnPropertyChanged(nameof(PreviewDeadline));
        OnPropertyChanged(nameof(HasPreviewDeadline));
        OnPropertyChanged(nameof(PreviewEvent));
        OnPropertyChanged(nameof(HasPreviewEvent));
        OnPropertyChanged(nameof(HasEditorTags));
        OnPropertyChanged(nameof(HasTagSuggestions));
        OnPropertyChanged(nameof(CanSave));
    }

    [RelayCommand]
    private void CloseEditor()
    {
        if (IsSaving) return;
        IsEditorOpen = false;
        EditorError = string.Empty;
    }

    [RelayCommand]
    private void ToggleEditorStatus() => EditorStatusOpen = !EditorStatusOpen;

    [RelayCommand]
    private void AddEditorTag()
    {
        var name = (NewEditorTag ?? string.Empty).Trim();
        if (name.Length == 0) return;

        if (name.Length > MaxTagLength)
        {
            EditorError = $"Название тега не должно быть длиннее {MaxTagLength} символов";
            return;
        }

        if (EditorTags.Any(t => t.Name.Equals(name, StringComparison.OrdinalIgnoreCase)))
        {
            NewEditorTag = string.Empty;
            return;
        }

        EditorTags.Add(new FeedTag(name));
        NewEditorTag = string.Empty;
        EditorError = string.Empty;
        RefreshTagSuggestions();
        OnPropertyChanged(nameof(HasEditorTags));
        OnPropertyChanged(nameof(CanSave));
    }

    [RelayCommand]
    private void AddSuggestedTag(FeedTag? tag)
    {
        if (tag is null) return;
        if (EditorTags.Any(t => t.Name.Equals(tag.Name, StringComparison.OrdinalIgnoreCase))) return;

        EditorTags.Add(new FeedTag(tag.Name));
        EditorError = string.Empty;
        RefreshTagSuggestions();
        OnPropertyChanged(nameof(HasEditorTags));
        OnPropertyChanged(nameof(CanSave));
    }

    [RelayCommand]
    private void RemoveEditorTag(FeedTag? tag)
    {
        if (tag is null) return;
        EditorTags.Remove(tag);
        RefreshTagSuggestions();
        OnPropertyChanged(nameof(HasEditorTags));
        OnPropertyChanged(nameof(CanSave));
    }

    private void RefreshTagSuggestions()
    {
        TagSuggestions.Clear();
        var used = EditorTags.Select(t => t.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var tag in _allTags.Where(t => !used.Contains(t)).Take(12))
            TagSuggestions.Add(new FeedTag(tag));
        OnPropertyChanged(nameof(HasTagSuggestions));
    }

    [RelayCommand]
    private async Task SaveQuestionnaire()
    {
        if (IsSaving) return;

        var title = (EditorTitle ?? string.Empty).Trim();
        var description = (EditorDescription ?? string.Empty).Trim();
        var eventName = (EditorEventName ?? string.Empty).Trim();
        var deadline = EditorDeadline is { } d ? DateOnly.FromDateTime(d) : (DateOnly?)null;
        var tags = EditorTags.Select(t => t.Name).ToList();

        if (title.Length == 0) { EditorError = "Введите название анкеты"; return; }
        if (title.Length > MaxTitleLength) { EditorError = $"Название не должно быть длиннее {MaxTitleLength} символов"; return; }
        if (description.Length == 0) { EditorError = "Добавьте описание анкеты"; return; }
        if (description.Length > MaxDescriptionLength) { EditorError = $"Описание не должно быть длиннее {MaxDescriptionLength} символов"; return; }
        if (eventName.Length > MaxEventNameLength) { EditorError = $"Название события не должно быть длиннее {MaxEventNameLength} символов"; return; }
        if (tags.Count == 0) { EditorError = "Добавьте хотя бы один тег"; return; }
        if (tags.Any(t => t.Length > MaxTagLength)) { EditorError = $"Название тега не должно быть длиннее {MaxTagLength} символов"; return; }

        IsSaving = true;
        EditorError = string.Empty;
        try
        {
            QuestionnaireDto saved;
            if (IsEditing)
            {
                saved = await _api.UpdateQuestionnaireAsync(_editingId, new UpdateQuestionnaireRequest(
                    Title: title,
                    Description: description,
                    Deadline: deadline,
                    EventName: string.IsNullOrWhiteSpace(eventName) ? null : eventName,
                    Status: EditorStatusOpen ? "open" : "closed",
                    Tags: tags));
            }
            else
            {
                saved = await _api.CreateQuestionnaireAsync(new CreateQuestionnaireRequest(
                    Title: title,
                    Description: description,
                    Deadline: deadline,
                    EventName: string.IsNullOrWhiteSpace(eventName) ? null : eventName,
                    Tags: tags));
            }

            var item = ToItem(saved);
            var existingIndex = -1;
            for (var i = 0; i < Questionnaires.Count; i++)
            {
                if (Questionnaires[i].Id == saved.Id)
                {
                    existingIndex = i;
                    break;
                }
            }

            if (existingIndex >= 0) Questionnaires[existingIndex] = item;
            else Questionnaires.Insert(0, item);

            NotifyQuestionnairesChanged();
            IsEditorOpen = false;
        }
        catch (UnauthorizedAccessException)
        {
            EditorError = "Сессия истекла. Войдите заново.";
        }
        catch (Exception ex)
        {
            EditorError = ExtractError(ex);
        }
        finally
        {
            IsSaving = false;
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
        return string.IsNullOrWhiteSpace(message) ? "Не удалось сохранить анкету" : message;
    }
}