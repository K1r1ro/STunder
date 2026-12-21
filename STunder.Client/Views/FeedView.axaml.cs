using System;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Avalonia.Input;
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

    private bool _animating;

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
        Card.ClearValue(Visual.RenderTransformProperty);
        Card.ClearValue(Visual.OpacityProperty);

        // подмена карточки в том же кадре — без промежуточного мелькания
        if (toRight)
            vm.RespondCommand.Execute(null);
        else
            vm.SkipCommand.Execute(null);

        // возвращаем плавные переходы из стиля Border#Card (для наклона)
        Card.ClearValue(Animatable.TransitionsProperty);

        _animating = false;
    }
}