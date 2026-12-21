using System;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using STunder.Client.Services;
using STunder.Shared;

namespace STunder.Client.ViewModels;

public enum ShellTab
{
    Feed,
    Chats,
    Profile
}

public partial class ShellViewModel : ObservableObject
{
    private readonly FeedViewModel _feed;
    private readonly ChatsViewModel _chats = new();
    private readonly ProfileViewModel _profile;

    public ShellViewModel(ApiClient api, TokenStore tokens, UserProfileDto user)
    {
        Api = api;
        Tokens = tokens;
        User = user;
        Settings = new SettingsViewModel(user);
        Settings.CloseRequested += () => IsSettingsOpen = false;
        Settings.LogoutRequested += () => LogoutRequested?.Invoke();
        _profile = new ProfileViewModel(user);
        _profile.LogoutRequested += () => LogoutRequested?.Invoke();
        _profile.SettingsRequested += () => IsSettingsOpen = true;
        SelectedTab = ShellTab.Feed;
        _feed = new FeedViewModel(api);
        CurrentPage = _feed;
    }

    public ApiClient Api { get; }
    public TokenStore Tokens { get; }
    public UserProfileDto User { get; }

    public event Action? LogoutRequested;

    public string FullName => string.Join(" ",
        new[] { User.LastName, User.FirstName, User.MiddleName }
            .Where(part => !string.IsNullOrWhiteSpace(part)));

    public string GroupLine => User.Group ?? string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsFeedActive))]
    [NotifyPropertyChangedFor(nameof(IsChatsActive))]
    [NotifyPropertyChangedFor(nameof(IsProfileActive))]
    private ShellTab _selectedTab;

    [ObservableProperty]
    private bool _isSettingsOpen;

    public SettingsViewModel Settings { get; }

    [ObservableProperty]
    private ObservableObject? _currentPage;

    public bool IsFeedActive => SelectedTab == ShellTab.Feed;
    public bool IsChatsActive => SelectedTab == ShellTab.Chats;
    public bool IsProfileActive => SelectedTab == ShellTab.Profile;

    partial void OnSelectedTabChanged(ShellTab value)
    {
        CurrentPage = value switch
        {
            ShellTab.Chats => _chats,
            ShellTab.Profile => _profile,
            _ => _feed
        };
    }

    [RelayCommand]
    private void ShowFeed() => SelectedTab = ShellTab.Feed;

    [RelayCommand]
    private void ShowChats() => SelectedTab = ShellTab.Chats;

    [RelayCommand]
    private void ShowProfile() => SelectedTab = ShellTab.Profile;
}