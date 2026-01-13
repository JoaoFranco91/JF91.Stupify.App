using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using JF91.Stupify.App.ViewModels;

namespace JF91.Stupify.App.Views;

public partial class PlaylistsView : UserControl
{
    public PlaylistsView()
    {
        InitializeComponent();
        
        // Listen to ScrollViewer.ScrollChanged bubbling up from inside the ListBox
        PlaylistsList.AddHandler(ScrollViewer.ScrollChangedEvent, OnScrollChanged, RoutingStrategies.Bubble);
        
        // Pull-to-refresh: use deferral
        RootRefresh.RefreshRequested += async (_, e) =>
        {
            var deferral = e.GetDeferral();
            try
            {
                if (DataContext is PlaylistsViewModel vm)
                    await vm.LoadAsync();
            }
            finally
            {
                deferral.Complete();
            }
        };
    }
    
    private async void OnScrollChanged(object? sender, ScrollChangedEventArgs e)
    {
        if (DataContext is not JF91.Stupify.App.ViewModels.PlaylistsViewModel vm) return;

        if (e.Source is not ScrollViewer sv) return;

        const double thresholdPx = 100;
        var distanceToBottom = sv.Extent.Height - (sv.Offset.Y + sv.Viewport.Height);

        if (distanceToBottom <= thresholdPx)
            await vm.LoadMoreAsync();
    }
}