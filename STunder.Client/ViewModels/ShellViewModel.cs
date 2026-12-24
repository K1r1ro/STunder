using System;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using STunder.Client.Services;
using System.Threading.Tasks;
using Avalonia.Threading;
using Avalonia.Media.Imaging;
using STunder.Shared;
using System.Security.Cryptography.X509Certificates;
using Avalonia.Markup.Xaml.MarkupExtensions;
using System.Threading;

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
    private readonly DispatcherTimer _refreshTimer;
    private bool _pageRefreshing;
    private bool _healthChecking;

    public ShellViewModel(ApiClient api, TokenStore tokens, UserProfileDto user)
    {
        Api = api;
        Tokens = tokens;
        User = user;
        Settings = new SettingsViewModel(api, user);
        Settings.CloseRequested += () => IsSettingsOpen = false;
        Settings.LogoutRequested += () => {StopMonitoring(); LogoutRequested?.Invoke();};
        Settings.ProfileUpdated += OnProfileUpdated;
        _profile = new ProfileViewModel(api, user);
        _profile.LogoutRequested += () => {StopMonitoring(); LogoutRequested?.Invoke();};
        _profile.SettingsRequested += () => IsSettingsOpen = true;
        _chats = new ChatsViewModel(api, user);
        Notifications = new NotificationsViewModel(api);
        Settings.NotificationSettingsChanged += () => _ = Notifications.RefreshAfterSettingsChangedAsync();
        Notifications.OpenChatRequested += id =>
        {
            SelectedTab = ShellTab.Chats;
            _=_chats.OpenChatAsync(id);
        };
        Notifications.SettingsRequested += () =>
        {
            Settings.ShowNotificationsCommand.Execute(null);
            IsSettingsOpen = true;
        };
        SelectedTab = ShellTab.Feed;
        _feed = new FeedViewModel(api);
        CurrentPage = _feed;
        IsOnboardingOpen = OnboardingStore.ShouldShow;
        _healthTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(5) };
        _healthTimer.Tick += async (_, _) => await CheckServerAsync();
        _healthTimer.Start();
        _refreshTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(10) };
        _refreshTimer.Tick += async (_, _) => await RefreshCurrentPageAsync();
        _refreshTimer.Start();
        _ = LoadAvatarAsync();
        _ = CheckServerAsync();
    }

    public ApiClient Api { get; }
    public TokenStore Tokens { get; }
    public ProfileViewModel Profile => _profile;
    public UserProfileDto User { get; private set; }
    public NotificationsViewModel Notifications { get; }

    public event Action? LogoutRequested;

    private void OnProfileUpdated(UserProfileDto profile)
    {
        User = profile;
        _profile.ApplyProfile(profile);
        OnPropertyChanged(nameof(FullName));
        OnPropertyChanged(nameof(GroupLine));
    }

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

        _ = Notifications.SetChatsActiveAsync(value == ShellTab.Chats);

        if (value == ShellTab.Feed)
        {
            _ = _feed.RefreshAsync();
        }
        else if (value == ShellTab.Profile)
        {
            _ = _profile.LoadMatchesAsync();
            _ = _profile.RefreshQuestionnairesAsync();
        }
    }

    private async Task RefreshCurrentPageAsync()
    {
        if (_pageRefreshing) return;
        _pageRefreshing = true;
        try
        {
            if (SelectedTab == ShellTab.Feed)
                await _feed.RefreshAsync();
            else if (SelectedTab == ShellTab.Profile)
                await _profile.RefreshQuestionnairesAsync();
        }
        finally
        {
            _pageRefreshing = false;
        }
    }

    [RelayCommand]
    private void ShowFeed()
    {
        if (SelectedTab == ShellTab.Feed)
            _ = _feed.RefreshAsync();
        else
            SelectedTab = ShellTab.Feed;
    }

    [RelayCommand]
    private void ShowChats() => SelectedTab = ShellTab.Chats;

    [RelayCommand]
    private void ShowProfile()
    {
        if (SelectedTab == ShellTab.Profile)
        {
            _ = _profile.LoadMatchesAsync();
            _ = _profile.RefreshQuestionnairesAsync();
        }
        else
        {
            SelectedTab = ShellTab.Profile;
        }
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsServerOffline))]
    private bool _isServerOnline = true;

    [ObservableProperty]
    private bool _isOnboardingOpen;

    [RelayCommand]
    private void CloseOnboarding()
    {
        OnboardingStore.MarkSeen();
        IsOnboardingOpen = false;
        Settings.ShowTooltips = false;
    }

    public bool IsServerOffline => !IsServerOnline;

    private async Task CheckServerAsync()
    {
        if (_healthChecking) return;
        _healthChecking = true;
        try
        {
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            IsServerOnline = await Api.IsServerAvailableAsync(cts.Token);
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
        _refreshTimer.Stop();
        _chats.Stop();
        Notifications.Stop();
        
    }
}