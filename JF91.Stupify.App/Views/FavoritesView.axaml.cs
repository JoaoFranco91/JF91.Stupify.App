using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using JF91.Stupify.App.Controls.MyPullToRefresh;
using JF91.Stupify.App.ViewModels;

namespace JF91.Stupify.App.Views;

public partial class FavoritesView : UserControl
{
    private PullToRefreshBehavior? _ptr;
    
    public FavoritesView()
    {
        InitializeComponent();
        
        // Infinite scroll: listen to ScrollViewer.ScrollChanged bubbling up from inside the ListBox
        FavoritesList.AddHandler(ScrollViewer.ScrollChangedEvent, OnScrollChanged, RoutingStrategies.Bubble);
        
        // Pull-to-refresh: use deferral
        RootRefresh.RefreshRequested += async (_, e) =>
        {
            var deferral = e.GetDeferral();
            try
            {
                if (DataContext is FavoritesViewModel vm)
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
        if (DataContext is not FavoritesViewModel vm) return;
        if (e.Source is not ScrollViewer sv) return;

        const double thresholdPx = 100;
        var distanceToBottom = sv.Extent.Height - (sv.Offset.Y + sv.Viewport.Height);

        if (distanceToBottom <= thresholdPx)
            await vm.LoadMoreAsync();
    }
    
    // Prevent the row-click button from firing when user taps the "..." menu button
    private void OnMenuPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        e.Handled = true;
    }
}