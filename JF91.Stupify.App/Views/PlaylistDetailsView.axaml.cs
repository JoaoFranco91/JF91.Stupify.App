using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using JF91.Stupify.App.ViewModels;

namespace JF91.Stupify.App.Views;

public partial class PlaylistDetailsView : UserControl
{
    private bool _tracksLoadMoreInFlight;
    
    public PlaylistDetailsView()
    {
        InitializeComponent();
        
        // ✅ Infinite scroll for playlist tracks
        TracksList.AddHandler(ScrollViewer.ScrollChangedEvent, OnTracksScrollChanged, RoutingStrategies.Bubble);
        
        // Pull-to-refresh: use deferral
        RootRefresh.RefreshRequested += async (_, e) =>
        {
            var deferral = e.GetDeferral();
            try
            {
                if (DataContext is PlaylistDetailsViewModel vm)
                {
                    if (vm.IsLoading) return;
                    await vm.ReloadAsync();
                }
            }
            finally
            {
                deferral.Complete();
            }
        };
    }
    
    private async void OnTracksScrollChanged(object? sender, ScrollChangedEventArgs e)
    {
        if (DataContext is not PlaylistDetailsViewModel vm) return;

        // only when details are loaded enough to have a playlist
        if (vm.Playlist is null) return;

        if (e.Source is not ScrollViewer sv) return;

        const double thresholdPx = 120;
        var distanceToBottom = sv.Extent.Height - (sv.Offset.Y + sv.Viewport.Height);
        if (distanceToBottom > thresholdPx) return;

        if (_tracksLoadMoreInFlight) return;
        if (vm.IsLoading || vm.IsTracksLoadingMore) return;

        _tracksLoadMoreInFlight = true;
        try
        {
            await vm.LoadMoreTracksAsync();
        }
        finally
        {
            _tracksLoadMoreInFlight = false;
        }
    }
    
    // Prevent row-click (PlayFrom) from firing when user taps the "..." menu button
    private void OnMenuPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        e.Handled = true;
    }
}