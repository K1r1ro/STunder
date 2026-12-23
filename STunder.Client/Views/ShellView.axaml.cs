using System;
using System.ComponentModel;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media.Transformation;
using Avalonia.Input;
using STunder.Client.ViewModels;

namespace STunder.Client.Views;

public partial class ShellView : UserControl
{
    // Появление страницы при переключении вкладки.
    private static readonly Transitions PageTransitions = new()
    {
        new TransformOperationsTransition
        {
            Property = Visual.RenderTransformProperty,
            Duration = TimeSpan.FromMilliseconds(240),
            Easing = new CubicEaseOut()
        },
        new DoubleTransition
        {
            Property = Visual.OpacityProperty,
            Duration = TimeSpan.FromMilliseconds(200)
        }
    };

    private void OnNotificationsBackdropPressed(object? sender, PointerPressedEventArgs e)
    {
        if (DataContext is ShellViewModel vm)
            vm.Notifications.IsOpen = false;
    }

    private void OnMiniProfileBackdropPressed(object? sender, PointerPressedEventArgs e)
    {
        if (!ReferenceEquals(e.Source, sender)) return;
        if (DataContext is ShellViewModel vm)
            vm.Notifications.CloseProfileCommand.Execute(null);
    }

    private static readonly Transitions IndicatorTransitions = new()
    {
        new ThicknessTransition
        {
            Property = Layoutable.MarginProperty,
            Duration = TimeSpan.FromMilliseconds(220),
            Easing = new CubicEaseInOut()
        },
        new DoubleTransition
        {
            Property = Layoutable.WidthProperty,
            Duration = TimeSpan.FromMilliseconds(220),
            Easing = new CubicEaseInOut()
        }
    };

    private ShellViewModel? _vm;
    private int _lastTabIndex;
    private int _enterVersion;
    private bool _indicatorReady;

    public ShellView()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
        LayoutUpdated += OnLayoutUpdated;
    }

    private void OnDataContextChanged(object? sender, EventArgs e)
    {
        if (_vm is not null)
            _vm.PropertyChanged -= OnVmPropertyChanged;

        _vm = DataContext as ShellViewModel;
        _indicatorReady = false;

        if (_vm is null) return;

        _vm.PropertyChanged += OnVmPropertyChanged;
        _lastTabIndex = (int)_vm.SelectedTab;
    }

    private void OnVmPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (_vm is null) return;

        if (e.PropertyName == nameof(ShellViewModel.CurrentPage))
        {
            // Вкладки идут по порядку Feed -> Chats -> Profile,
            // поэтому по индексу понимаем, с какой стороны въезжать.
            var index = (int)_vm.SelectedTab;
            var direction = index >= _lastTabIndex ? 1 : -1;
            _lastTabIndex = index;
            PlayPageEnter(direction);
        }
        else if (e.PropertyName == nameof(ShellViewModel.SelectedTab))
        {
            // После раскладки, чтобы размеры кнопок были актуальны.
            Avalonia.Threading.Dispatcher.UIThread.Post(() => UpdateNavIndicator(animate: true));
        }
    }

    private void OnLayoutUpdated(object? sender, EventArgs e)
    {
        if (_indicatorReady || _vm is null || FeedTab.Bounds.Width <= 0)
            return;

        _indicatorReady = true;
        UpdateNavIndicator(animate: false);
    }

    // Полоска под активную вкладку.
    private void UpdateNavIndicator(bool animate)
    {
        var target = _vm?.SelectedTab switch
        {
            ShellTab.Chats => ChatsTab,
            ShellTab.Profile => ProfileTab,
            _ => FeedTab
        };

        if (target.Bounds.Width <= 0)
            return;

        var point = target.TranslatePoint(new Point(0, 0), NavHost);
        if (point is null)
            return;

        NavIndicator.Transitions = animate ? IndicatorTransitions : null;
        NavIndicator.Margin = new Thickness(point.Value.X, 0, 0, 2);
        NavIndicator.Width = target.Bounds.Width;
    }

    private async void PlayPageEnter(int direction)
    {
        var version = ++_enterVersion;

        // Стартовое состояние — без анимации, чтобы не было видно кадра сбоку.
        PageHost.Transitions = null;
        PageHost.RenderTransform = TransformOperations.Parse(
            $"translate({30 * direction}px, 0px)");
        PageHost.Opacity = 0;

        await Task.Delay(16); // даём кадру зафиксировать стартовое состояние
        if (version != _enterVersion) return;

        // Въезд на место.
        PageHost.Transitions = PageTransitions;
        PageHost.RenderTransform = TransformOperations.Parse("translate(0px, 0px)");
        PageHost.Opacity = 1;

        await Task.Delay(260);
        if (version != _enterVersion) return;

        // Чистим временные значения, чтобы страница жила обычной жизнью.
        PageHost.Transitions = null;
        PageHost.ClearValue(Visual.RenderTransformProperty);
        PageHost.ClearValue(Visual.OpacityProperty);
    }
}