using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Markup.Xaml;

namespace JF91.Stupify.App.Views;

public partial class PlaylistDetailsView : UserControl
{
    public PlaylistDetailsView()
    {
        InitializeComponent();
    }
    
    // Prevent row-click (PlayFrom) from firing when user taps the "..." menu button
    private void OnMenuPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        e.Handled = true;
    }
}