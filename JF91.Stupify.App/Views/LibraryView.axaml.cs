using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Avalonia.VisualTree;
using JF91.Stupify.App.ViewModels;

namespace JF91.Stupify.App.Views;

public partial class LibraryView : UserControl
{
    private ScrollViewer? _scroll;
    private bool _hooked;
    
    public LibraryView()
    {
        InitializeComponent();
        
        // Listen to ScrollViewer.ScrollChanged bubbling up from inside the ListBox
        TracksListBox.AddHandler(ScrollViewer.ScrollChangedEvent, OnScrollChanged, RoutingStrategies.Bubble);
        
        // Pull-to-refresh: use deferral
        RootRefresh.RefreshRequested += async (_, e) =>
        {
            var deferral = e.GetDeferral();
            try
            {
                if (DataContext is LibraryViewModel vm)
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
        if (DataContext is not LibraryViewModel vm) return;

        // The ScrollViewer that actually raised the event
        if (e.Source is not ScrollViewer sv) return;

        const double thresholdPx = 100;

        var distanceToBottom = sv.Extent.Height - (sv.Offset.Y + sv.Viewport.Height);

        if (distanceToBottom <= thresholdPx)
        {
            await vm.LoadMoreAsync();
        }
    }
    
    private void OnMenuPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        // Prevent the parent row Button click from firing when tapping the "..." menu
        e.Handled = true;
    }
}