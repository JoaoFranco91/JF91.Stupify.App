using System;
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
    private Point? _swipeStart;
    private DateTimeOffset _swipeStartTime;
    private bool _swipeTracking;

    // tweak to taste
    private const double MinSwipeDistance = 70;     // px
    private const double MaxVerticalDrift = 50;     // px
    private static readonly TimeSpan MaxSwipeTime = TimeSpan.FromMilliseconds(450);
    
    public PlayerView()
    {
        InitializeComponent();

        // Commit seek when user finishes dragging
        SeekSlider.AddHandler(PointerPressedEvent, OnSeekPressed, RoutingStrategies.Tunnel);
        SeekSlider.AddHandler(PointerReleasedEvent, OnSeekReleased, RoutingStrategies.Tunnel);
        
        AttachedToVisualTree += (_, __) => Focus();
        
        var host = this.FindControl<Border>("TrackInfoGestureHost");

        // Tunnel + handledEventsToo => works even when starting on TextBlocks
        host.AddHandler(InputElement.PointerPressedEvent, OnSwipePressed, RoutingStrategies.Tunnel, handledEventsToo: true);
        host.AddHandler(InputElement.PointerMovedEvent, OnSwipeMoved, RoutingStrategies.Tunnel, handledEventsToo: true);
        host.AddHandler(InputElement.PointerReleasedEvent, OnSwipeReleased, RoutingStrategies.Tunnel, handledEventsToo: true);
        host.AddHandler(InputElement.PointerCaptureLostEvent, OnSwipeCaptureLost, RoutingStrategies.Tunnel, handledEventsToo: true);
    }
    
    private void OnSwipePressed(object? sender, PointerPressedEventArgs e)
    {
        if (sender is not Control host)
            return;

        // Track only primary touch/press
        var pt = e.GetCurrentPoint(host);
        if (!pt.Properties.IsLeftButtonPressed)
            return;

        _swipeStart = pt.Position;
        _swipeStartTime = DateTimeOffset.UtcNow;
        _swipeTracking = true;

        // Capture pointer so we keep receiving move/release even if finger leaves the area
        e.Pointer.Capture(host);

        // Don't mark handled here; let normal UI work (if any)
    }

    private void OnSwipeMoved(object? sender, PointerEventArgs e)
    {
        if (!_swipeTracking || _swipeStart is null || sender is not Control host)
            return;

        // Optional: you can decide to mark handled once horizontal intent is clear
        // but we’ll keep it simple and only act on release.
    }

    private void OnSwipeReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (!_swipeTracking || _swipeStart is null || sender is not Control host)
            return;

        try
        {
            var end = e.GetPosition(host);
            var start = _swipeStart.Value;

            var dx = end.X - start.X;
            var dy = end.Y - start.Y;

            var elapsed = DateTimeOffset.UtcNow - _swipeStartTime;

            // Validate swipe
            if (elapsed > MaxSwipeTime)
                return;

            if (Math.Abs(dy) > MaxVerticalDrift)
                return;

            if (Math.Abs(dx) < MinSwipeDistance)
                return;

            // Direction
            var queue = AppServices.GetRequired<IPlaybackQueue>();

            if (dx < 0)
                _ = queue.NextAsync();      // swipe left
            else
                _ = queue.PreviousAsync();  // swipe right

            e.Handled = true;
        }
        finally
        {
            CleanupSwipe(e.Pointer);
        }
    }

    private void OnSwipeCaptureLost(object? sender, PointerCaptureLostEventArgs e)
    {
        CleanupSwipe(e.Pointer);
    }

    private void CleanupSwipe(IPointer pointer)
    {
        _swipeTracking = false;
        _swipeStart = null;

        if (pointer.Captured is not null)
            pointer.Capture(null);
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