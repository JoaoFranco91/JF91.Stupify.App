using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using JF91.Stupify.App.Composition;
using JF91.Stupify.App.Core.Abstractions.Playback;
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
        
        var host = this.FindControl<Border>("TrackInfoGestureHost");

        // We only need the "ended" event to trigger the command once.
        host.AddHandler(Gestures.PullGestureEndedEvent, OnTrackInfoPullEnded, handledEventsToo: true);

        // Optional: if you want to prevent other gesture handling while swiping, you can also listen to PullGestureEvent.
        // host.AddHandler(Gestures.PullGestureEvent, OnTrackInfoPulling, handledEventsToo: true);
    }
    
    private void OnTrackInfoPullEnded(object? sender, PullGestureEndedEventArgs e)
    {
        if (DataContext is not JF91.Stupify.App.ViewModels.PlayerViewModel vm)
            return;
        
        var queue = AppServices.GetRequired<IPlaybackQueue>();

        // Decide based on direction
        switch (e.PullDirection)
        {
            case PullDirection.RightToLeft:
                queue.NextAsync();
                e.Handled = true;
                break;

            case PullDirection.LeftToRight:
                queue.PreviousAsync();
                e.Handled = true;
                break;
        }
    }

    // Optional (only if you want to "lock" gestures early)
    // private void OnTrackInfoPulling(object? sender, PullGestureEventArgs e)
    // {
    //     // You can set e.Handled = true; here if you notice conflicts in your layout
    // }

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