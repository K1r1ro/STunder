using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Avalonia.Media.Imaging;
using STunder.Shared;

namespace STunder.Client.ViewModels;

// Заглушка
public sealed record MyQuestionnaire(string Title, string Status, string Responses);

// Экран "Профиль" заглушки
public partial class ProfileViewModel : ObservableObject
{
    // Профиль из App.Axaml
    public ProfileViewModel(UserProfileDto user)
    {
        User = user;
        _ = LoadAvatarAsync();

        // Теги-заглушки
        Tags.Add(new FeedTag("Дизайнер"));
        Tags.Add(new FeedTag("Программист"));
        Tags.Add(new FeedTag("UI/UX"));

        // Анкеты-заглушки
        Questionnaires.Add(new MyQuestionnaire("Клиент для расписания", "Открыта", "3 отклика"));

        // Статистика-заглушка
        ResponsesCount = 3;
        MatchesCount = 1;
    }

    public UserProfileDto User { get; }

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

    // "О себе" — заглушка до появления поля description в профиле.
    public string AboutText =>
        "Студент, участвую в хакатонах. Ищу команду для проектов по веб-разработке и дизайну интерфейсов.";

    // Теги и список анкет
    public ObservableCollection<FeedTag> Tags { get; } = new();
    public ObservableCollection<MyQuestionnaire> Questionnaires { get; } = new();

    // Анкеты? для пустого состояния в правой колонке
    public bool HasQuestionnaires => Questionnaires.Count > 0;
    public bool IsEmptyQuestionnaires => !HasQuestionnaires;

    // Статистика (заглушки)
    public int ResponsesCount { get; }
    public int MatchesCount { get; }
    public int QuestionnairesCount => Questionnaires.Count;

    // "Открыть настройки"
    public event Action? SettingsRequested;
    [RelayCommand]
    private void OpenSettings() => SettingsRequested?.Invoke();

    // "Создать анкету" заглушка
    [RelayCommand]
    private void CreateQuestionnaire()
    {
        // TODO: открыть редактор анкеты.
    }

    [RelayCommand]
    private void EditQuestionnaire(MyQuestionnaire? item)
    {
        // TODO: открыть редактор анкеты с данными item
    }

    // "Выйти" App чистит токен и показывает вход
    [RelayCommand]
    private void Logout() => LogoutRequested?.Invoke();
}