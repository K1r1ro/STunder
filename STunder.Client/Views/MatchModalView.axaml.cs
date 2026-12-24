using Avalonia.Controls;
using Avalonia.Input;
using STunder.Client.ViewModels;

namespace STunder.Client.Views;

public partial class MatchModalView : UserControl
{
    public MatchModalView()
    {
        InitializeComponent();
    }

    private void OnBackdropPressed(object? sender, PointerPressedEventArgs e)
    {
        if (DataContext is NotificationsViewModel vm)
            vm.DismissMatchCommand.Execute(null);
    }
}