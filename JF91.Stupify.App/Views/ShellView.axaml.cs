using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using JF91.Stupify.App.ViewModels;

namespace JF91.Stupify.App.Views;

public partial class ShellView : UserControl
{
    public ShellView()
    {
        InitializeComponent();
        
        // Make mini seek behave like the main player slider:
        // - Begin seek on press
        // - Commit on release
        MiniSeekSlider.AddHandler(PointerPressedEvent, OnMiniSeekPressed, RoutingStrategies.Tunnel);
        MiniSeekSlider.AddHandler(PointerReleasedEvent, OnMiniSeekReleased, RoutingStrategies.Tunnel);
    }
    
    private void OnMiniSeekPressed(object? sender, PointerPressedEventArgs e)
    {
        if (DataContext is ShellViewModel shell)
            shell.NowPlaying.BeginMiniSeek();
    }

    private async void OnMiniSeekReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (DataContext is ShellViewModel shell)
            await shell.NowPlaying.CommitMiniSeekAsync();
    }
    
    private void OnPlayerBackdropPressed(object? sender, PointerPressedEventArgs e)
    {
        if (DataContext is ShellViewModel vm)
        {
            // close sheet
            vm.ClosePlayerSheetCommand.Execute(null);
            e.Handled = true;
        }
    }
    
    private void OnAddToPlaylistBackdropPressed(object? sender, PointerPressedEventArgs e)
    {
        if (DataContext is ShellViewModel vm)
        {
            vm.CloseAddToPlaylistSheetCommand.Execute(null);
            e.Handled = true;
        }
    }
    
    private void OnCreatePlaylistBackdropPressed(object? sender, PointerPressedEventArgs e)
    {
        if (DataContext is ShellViewModel vm)
        {
            vm.CreatePlaylist.CloseCommand.Execute(null);
            e.Handled = true;
        }
    }
    
    private void OnAddToPlaylistModalBackdropPressed(object? sender, PointerPressedEventArgs e)
    {
        if (DataContext is ShellViewModel vm)
        {
            vm.AddToPlaylist.CloseCommand.Execute(null);
            e.Handled = true;
        }
    }

    private void OnModalCardPressed(object? sender, PointerPressedEventArgs e)
    {
        e.Handled = true; // prevent backdrop close when clicking inside the card
    }
}