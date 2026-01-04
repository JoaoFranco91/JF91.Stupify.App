using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Markup.Xaml;

namespace JF91.Stupify.App.Views;

public partial class UpNextView : UserControl
{
    public UpNextView()
    {
        InitializeComponent();
    }
    
    private void OnMenuPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        // Prevent parent row Button click from firing when tapping the "..." menu
        e.Handled = true;
    }
}