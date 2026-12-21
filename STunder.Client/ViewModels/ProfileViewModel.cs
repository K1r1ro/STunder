using System;
using System.Collections.ObjectModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using STunder.Shared;

namespace STunder.Client.ViewModels;

// Одна строка в списке «Мои анкеты». Пока заглушка, позже — DTO с сервера.
public sealed record MyQuestionnaire(string Title, string Status, string Responses);

// ViewModel экрана «Профиль»: показывает данные вошедшего пользователя,
// его теги, статистику и список своих анкет (пока на локальных заглушках).
public partial class ProfileViewModel : ObservableObject
{
    // Профиль приходит из App.axaml.cs (результат входа/GET /api/me).
    public ProfileViewModel(UserProfileDto user)
    {
        User = user;

        // Теги-заглушки: в UserProfileDto их пока нет, появятся вместе с API.
        Tags.Add(new FeedTag("Дизайнер"));
        Tags.Add(new FeedTag("Программист"));
        Tags.Add(new FeedTag("UI/UX"));

        // Анкеты-заглушки: список своих анкет.
        Questionnaires.Add(new MyQuestionnaire("Клиент для расписания", "Открыта", "3 отклика"));

        // Статистика-заглушка до появления /api/me/stats.
        ResponsesCount = 3;
        MatchesCount = 1;
    }

    public UserProfileDto User { get; }

    // Событие для ShellViewModel: пользователь нажал «Выйти».
    // Сама VM не знает про окна и навигацию.
    public event Action? LogoutRequested;

    // ФИО одной строкой, пустые части (отчество) пропускаются.
    public string FullName => string.Join(" ",
        new[] { User.LastName, User.FirstName, User.MiddleName }
            .Where(p => !string.IsNullOrWhiteSpace(p)));

    // Инициалы для круга-аватара: первые буквы фамилии и имени.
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

    // Группа и филиал через точку; пустые значения не выводятся.
    public string GroupLine => string.Join(" · ",
        new[] { User.Group, User.Branch }
            .Where(p => !string.IsNullOrWhiteSpace(p)));

    // Возраст и когорта (если пришли из журнала).
    public string AgeLine => User.Age is > 0 ? $"Возраст: {User.Age}" : string.Empty;
    public string CohortLine => string.IsNullOrWhiteSpace(User.Cohort) ? string.Empty : $"Поток: {User.Cohort}";

    // Есть ли ссылка на аватар (картинку пока не грузим, показываем инициалы).
    public bool HasAvatarUrl => !string.IsNullOrWhiteSpace(User.AvatarUrl);

    // «О себе» — заглушка до появления поля description в профиле.
    public string AboutText =>
        "Студент, участвую в хакатонах. Ищу команду для проектов по веб-разработке и дизайну интерфейсов.";

    // Теги и список анкет. ObservableCollection — UI обновляется сам.
    public ObservableCollection<FeedTag> Tags { get; } = new();
    public ObservableCollection<MyQuestionnaire> Questionnaires { get; } = new();

    // Есть ли анкеты: для пустого состояния в правой колонке.
    public bool HasQuestionnaires => Questionnaires.Count > 0;
    public bool IsEmptyQuestionnaires => !HasQuestionnaires;

    // Статистика (числа-заглушки).
    public int ResponsesCount { get; }
    public int MatchesCount { get; }
    public int QuestionnairesCount => Questionnaires.Count;

    // «Открыть настройки»
    public event Action? SettingsRequested;
    [RelayCommand]
    private void OpenSettings() => SettingsRequested?.Invoke();

    // «Создать анкету» — следующий экран (редактор анкеты), пока заглушка.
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

    // «Выйти»: сообщаем наверх, дальше App чистит токен и показывает вход.
    [RelayCommand]
    private void Logout() => LogoutRequested?.Invoke();
}