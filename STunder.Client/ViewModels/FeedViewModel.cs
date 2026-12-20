using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace STunder.Client.ViewModels;

// заглушка
public sealed record FeedTag(string Name);

public partial class FeedViewModel : ObservableObject
{
    private sealed record Card(
        string Author, string Group, string Title, string Description,
        string[] Tags, string Deadline, string EventName);

    private readonly List<Card> _cards = new()
    {
        new Card(
            "Замятин Владимир", "РПО 24/1",
            "Клиент для расписания",
            "Ищем в команду дизайнера интерфейсов и фронтендера. Дизайн-система уже собрана — осталось сверстать основные экраны.",
            new[] { "Дизайнер", "Программист" },
            "20 декабря 2026",
            "Цифровой прорыв 2026")
    };

    private int _index;

    public ObservableCollection<FeedTag> Tags { get; } = new();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEmpty))]
    private bool _hasCard;

    [ObservableProperty] private string _authorName = string.Empty;
    [ObservableProperty] private string _authorGroup = string.Empty;
    [ObservableProperty] private string _title = string.Empty;
    [ObservableProperty] private string _description = string.Empty;
    [ObservableProperty] private string _deadlineLine = string.Empty;
    [ObservableProperty] private string _eventLine = string.Empty;

    public bool IsEmpty => !HasCard;

    public FeedViewModel() => Load();

    private void Load()
    {
        if (_index < 0 || _index >= _cards.Count)
        {
            HasCard = false;
            Tags.Clear();
            AuthorName = AuthorGroup = Title = Description = DeadlineLine = EventLine = string.Empty;
            return;
        }

        var c = _cards[_index];
        AuthorName = c.Author;
        AuthorGroup = c.Group;
        Title = c.Title;
        Description = c.Description;
        DeadlineLine = $"Срок набора: {c.Deadline}";
        EventLine = $"Хакатон «{c.EventName}»";

        Tags.Clear();
        foreach (var t in c.Tags)
            Tags.Add(new FeedTag(t));

        HasCard = true;
    }

    private void Next()
    {
        if (!HasCard) return;
        _index++;
        Load();
    }

    [RelayCommand]
    private void Respond() => Next();

    [RelayCommand]
    private void Skip() => Next();

    [RelayCommand]
    private void Back()
    {
        if (_index <= 0) return;
        _index--;
        Load();
    }
}