using System;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Threading;

namespace STunder.Client.Views;

public partial class OnboardingView : UserControl
{
    private const int FrameCount = 20;
    private const int Fps = 5;

    private readonly Bitmap[] _frames = new Bitmap[FrameCount];
    private readonly DispatcherTimer _timer;
    private int _index;
    private bool _wasVisible;

    public OnboardingView()
    {
        InitializeComponent();

        for (var i = 0; i < FrameCount; i++)
        {
            var uri = new Uri($"avares://STunder.Client/Assets/guide/frame_{i:00}.png");
            _frames[i] = new Bitmap(AssetLoader.Open(uri));
        }

        GuideClip.Source = _frames[0];

        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1000 / Fps) };
        _timer.Tick += (_, _) => OnTick();
    }

    protected override void OnAttachedToVisualTree(Avalonia.VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _wasVisible = false;
        _timer.Start();
    }

    protected override void OnDetachedFromVisualTree(Avalonia.VisualTreeAttachmentEventArgs e)
    {
        _timer.Stop();
        base.OnDetachedFromVisualTree(e);
    }

    private void OnTick()
    {
        if (!IsEffectivelyVisible)
        {
            _wasVisible = false;
            return;
        }

        // Гайд открыли заново — ролик начинается с первого кадра.
        if (!_wasVisible)
        {
            _wasVisible = true;
            Reset();
            return;
        }

        _index = (_index + 1) % FrameCount;
        GuideClip.Source = _frames[_index];
    }

    private void OnClipPressed(object? sender, PointerPressedEventArgs e)
    {
        Reset();
    }

    private void Reset()
    {
        _index = 0;
        GuideClip.Source = _frames[0];
    }
}
