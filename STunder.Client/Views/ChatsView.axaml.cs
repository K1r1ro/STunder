using System.Collections.Specialized;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using STunder.Client.ViewModels;

namespace STunder.Client.Views;

public partial class ChatsView : UserControl
{
    private ChatsViewModel? _vm;

    public ChatsView()
    {
        InitializeComponent();
        DataContextChanged += (_, _) => AttachVm();
    }

    private void AttachVm()
    {
        if (_vm is not null)
            _vm.Messages.CollectionChanged -= OnMessagesChanged;

        _vm = DataContext as ChatsViewModel;

        if (_vm is not null)
            _vm.Messages.CollectionChanged += OnMessagesChanged;
    }

    private void OnMessagesChanged(object? sender, NotifyCollectionChangedEventArgs e) => ScrollToEnd();

    // Enter отправляет сообщение.
    private void OnInputKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;
        e.Handled = true;
        _vm?.SendMessageCommand.Execute(null);
    }

    private void OnSendClick(object? sender, RoutedEventArgs e) => ScrollToEnd();

    private void OnChatClick(object? sender, RoutedEventArgs e) => ScrollToEnd();

    private void ScrollToEnd()
    {
        Dispatcher.UIThread.Post(() => MessagesScroll.ScrollToEnd());
    }
}