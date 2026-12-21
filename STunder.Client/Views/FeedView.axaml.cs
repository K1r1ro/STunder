using System;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media.Transformation;
using STunder.Client.ViewModels;

namespace STunder.Client.Views;

public partial class FeedView : UserControl
{
    private static readonly Transitions FlyTransitions = new()
    {
        new TransformOperationsTransition
        {
            Property = Visual.RenderTransformProperty,
            Duration = TimeSpan.FromMilliseconds(260),
            Easing = new CubicEaseIn()
        },
        new DoubleTransition
        {
            Property = Visual.OpacityProperty,
            Duration = TimeSpan.FromMilliseconds(260)
        }
    };

    private static readonly Transitions EnterTransitions = new()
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
            Duration = TimeSpan.FromMilliseconds(240)
        }
    };

    private bool _animating;

    private int _lastFlyDirection = 1;

    public FeedView()
    {
        InitializeComponent();
    }

    private FeedViewModel? Vm => DataContext as FeedViewModel;

    private void OnLeftEnter(object? sender, PointerEventArgs e) => SetTilt("tilt-left");
    private void OnLeftExit(object? sender, PointerEventArgs e) => Card.Classes.Remove("tilt-left");

    private void OnRightEnter(object? sender, PointerEventArgs e) => SetTilt("tilt-right");
    private void OnRightExit(object? sender, PointerEventArgs e) => Card.Classes.Remove("tilt-right");

    private void SetTilt(string cls)
    {
        if (_animating || Vm is null || !Vm.HasCard) return;
        Card.Classes.Remove("tilt-left");
        Card.Classes.Remove("tilt-right");
        Card.Classes.Add(cls);
    }

    private void OnLeftPressed(object? sender, PointerPressedEventArgs e)
    {
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
        e.Handled = true;
        _ = FlyOutAsync(toRight: false);
    }

    private void OnRightPressed(object? sender, PointerPressedEventArgs e)
    {
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
        e.Handled = true;
        _ = FlyOutAsync(toRight: true);
    }

    private async Task FlyOutAsync(bool toRight)
    {
        var vm = Vm;
        if (_animating || vm is null || !vm.HasCard) return;
        _animating = true;

        Card.Classes.Remove("tilt-left");
        Card.Classes.Remove("tilt-right");

        var sign = toRight ? 1 : -1;

        // ускоренный переход только на время вылета
        Card.Transitions = FlyTransitions;
        Card.RenderTransform = TransformOperations.Parse(
            $"rotate({24 * sign}deg) translate({900 * sign}px, 80px)");
        Card.Opacity = 0;

        await Task.Delay(280);

        // мгновенный сброс без анимации
        Card.Transitions = null;
        Card.RenderTransform = TransformOperations.Parse("translate(0px, 0px)");
        Card.Opacity = 0;

        // подмена карточки в том же кадре — без промежуточного мелькания
        if (toRight)
            await vm.RespondCommand.ExecuteAsync(null);
        else
            await vm.SkipCommand.ExecuteAsync(null);

        if (vm.HasCard)
            await PlayEnterAsync(fromX: 0, fromY: 18, fromAngle: 0);

        ResetCardVisuals();
        _animating = false;
    }

    private async void OnBackClick(object? sender, RoutedEventArgs e)
    {
        var vm = Vm;
        if (_animating || vm is null || !vm.CanGoBack) return;
        _animating = true;

        Card.Classes.Remove("tilt-left");
        Card.Classes.Remove("tilt-right");

        // Прячем текущую карточку перед подменой на предыдущую.
        Card.Transitions = null;
        Card.RenderTransform = TransformOperations.Parse("translate(0px, 0px)");
        Card.Opacity = 0;

        vm.BackCommand.Execute(null);

        // Старая карточка возвращается с той стороны, куда она улетела.
        if (vm.HasCard)
            await PlayEnterAsync(
                fromX: _lastFlyDirection * 90,
                fromY: 0,
                fromAngle: _lastFlyDirection * 8);

        ResetCardVisuals();
        _animating = false;
    }

    // Мини-анимация появления карточки: из стартового сдвига/наклона в центр.
    private async Task PlayEnterAsync(int fromX, int fromY, int fromAngle)
    {
        Card.Transitions = null;
        Card.RenderTransform = TransformOperations.Parse(
            $"translate({fromX}px, {fromY}px) rotate({fromAngle}deg) scale(0.96)");
        Card.Opacity = 0;

        await Task.Delay(16); // даём кадру зафиксировать стартовое состояние

        Card.Transitions = EnterTransitions;
        Card.RenderTransform = TransformOperations.Parse("translate(0px, 0px) rotate(0deg) scale(1)");
        Card.Opacity = 1;

        await Task.Delay(260);
    }

    private void ResetCardVisuals()
    {
        Card.Transitions = null;
        Card.ClearValue(Visual.RenderTransformProperty);
        Card.ClearValue(Visual.OpacityProperty);
        Card.ClearValue(Animatable.TransitionsProperty);
    }
}