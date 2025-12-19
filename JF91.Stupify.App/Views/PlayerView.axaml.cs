using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using JF91.Stupify.App.ViewModels;

namespace JF91.Stupify.App.Views;

public partial class PlayerView : UserControl
{
    public PlayerView()
    {
        InitializeComponent();

        // Commit seek when user finishes dragging
        SeekSlider.AddHandler(PointerPressedEvent, OnSeekPressed, RoutingStrategies.Tunnel);
        SeekSlider.AddHandler(PointerReleasedEvent, OnSeekReleased, RoutingStrategies.Tunnel);
        
        AttachedToVisualTree += (_, __) => Focus();
    }

    private void OnSeekPressed(object? sender, PointerPressedEventArgs e)
    {
        if (DataContext is PlayerViewModel vm)
            vm.BeginSeek();
    }

    private async void OnSeekReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (DataContext is PlayerViewModel vm)
            await vm.CommitSeekAsync();
    }
    
    private async void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (DataContext is not PlayerViewModel vm) return;

        switch (e.Key)
        {
            case Key.Space:
                e.Handled = true;
                await vm.TogglePlayCommand.ExecuteAsync(null);
                break;

            case Key.Left:
                e.Handled = true;
                await vm.SeekRelativeAsync(-5); // implement below
                break;

            case Key.Right:
                e.Handled = true;
                await vm.SeekRelativeAsync(+5);
                break;
        }
    }
}