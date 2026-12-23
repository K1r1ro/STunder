using System;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using STunder.Client.Services;
using System.Threading.Tasks;
using Avalonia.Threading;
using Avalonia.Media.Imaging;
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
    private readonly ChatsViewModel _chats;
    private readonly ProfileViewModel _profile;
    private readonly DispatcherTimer _healthTimer;
    private bool _healthChecking;

    public ShellViewModel(ApiClient api, TokenStore tokens, UserProfileDto user)
    {
        Api = api;
        Tokens = tokens;
        User = user;
        Settings = new SettingsViewModel(user);
        Settings.CloseRequested += () => IsSettingsOpen = false;
        Settings.LogoutRequested += () => {StopMonitoring(); LogoutRequested?.Invoke();};
        _profile = new ProfileViewModel(api, user);
        _profile.LogoutRequested += () => {StopMonitoring(); LogoutRequested?.Invoke();};
        _profile.SettingsRequested += () => IsSettingsOpen = true;
        _chats = new ChatsViewModel(api, user);
        SelectedTab = ShellTab.Feed;
        _feed = new FeedViewModel(api);
        CurrentPage = _feed;
        _healthTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(5) };
        _healthTimer.Tick += async (_, _) => await CheckServerAsync();
        _healthTimer.Start();
        _ = LoadAvatarAsync();
        _ = CheckServerAsync();
    }

    public ApiClient Api { get; }
    public TokenStore Tokens { get; }
    public ProfileViewModel Profile => _profile;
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

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsServerOffline))]
    private bool _isServerOnline = true;

    public bool IsServerOffline => !IsServerOnline;

    private async Task CheckServerAsync()
    {
        if (_healthChecking) return;
        _healthChecking = true;
        try
        {
            IsServerOnline = await Api.IsServerAvailableAsync();
        }
        finally
        {
            _healthChecking = false;
        }
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasAvatarImage))]
    private Bitmap? _avatarImage;

    public bool HasAvatarImage => AvatarImage is not null;

    private async Task LoadAvatarAsync()
    {
        AvatarImage = await AvatarLoader.LoadAsync(User.AvatarUrl);
    }

    public void StopMonitoring()
    {
        _healthTimer.Stop();
        _chats.Stop();
        
    }

    [RelayCommand]
    private void ShowFeed() => SelectedTab = ShellTab.Feed;

    [RelayCommand]
    private void ShowChats() => SelectedTab = ShellTab.Chats;

    [RelayCommand]
    private void ShowProfile() => SelectedTab = ShellTab.Profile;
}