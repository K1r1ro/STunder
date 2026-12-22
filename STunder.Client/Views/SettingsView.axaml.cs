using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Transformation;
using STunder.Client.ViewModels;

namespace STunder.Client.Views;

public partial class SettingsView : UserControl
{
    private SettingsViewModel? _vm;
    private bool _dotPlaced;

    public SettingsView()
    {
        InitializeComponent();
        DataContextChanged += (_, _) => AttachVm();
        Loaded += (_, _) => UpdateThemeDot();
        SizeChanged += (_, _) => UpdateThemeDot();
    }

    private void AttachVm()
    {
        if (_vm is not null)
            _vm.PropertyChanged -= OnVmPropertyChanged;

        _vm = DataContext as SettingsViewModel;

        if (_vm is not null)
            _vm.PropertyChanged += OnVmPropertyChanged;

        _dotPlaced = false;
        UpdateThemeDot();
    }

    private void OnVmPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(SettingsViewModel.IsDarkTheme)
            or nameof(SettingsViewModel.IsLightTheme)
            or nameof(SettingsViewModel.IsSystemTheme))
        {
            UpdateThemeDot();
        }
    }

    private void UpdateThemeDot()
    {
        if (_vm is null) return;

        var target = _vm.IsLightTheme ? LightDot
                   : _vm.IsSystemTheme ? SystemDot
                   : DarkDot;

        var p = target.TranslatePoint(new Point(0, 0), ThemeGrid);
        if (p is null) return;

        var x = p.Value.X.ToString(System.Globalization.CultureInfo.InvariantCulture);
        var y = p.Value.Y.ToString(System.Globalization.CultureInfo.InvariantCulture);
        var transform = TransformOperations.Parse($"translate({x}px, {y}px)");

        if (!_dotPlaced)
        {
            // Первое позиционирование — без анимации, чтобы кружок не «влетал» из угла.
            _dotPlaced = true;
            var transitions = ThemeDot.Transitions;
            ThemeDot.Transitions = null;
            ThemeDot.RenderTransform = transform;
            ThemeDot.IsVisible = true;
            ThemeDot.Transitions = transitions;
            return;
        }

        ThemeDot.RenderTransform = transform;
    }
}