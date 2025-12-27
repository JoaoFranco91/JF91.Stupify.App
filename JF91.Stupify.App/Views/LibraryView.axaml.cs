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
    }
    
    private async void OnRowPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        // If user pressed inside the flyout "..." button (or any button inside the row),
        // don't treat it as a row tap.
        if (e.Source is Visual v && v.FindAncestorOfType<Button>() is { } btn)
        {
            // allow your "..." button to work normally
            // (you can tighten this condition if you want)
            if (btn.Flyout is not null)
                return;
        }

        if (DataContext is not LibraryViewModel vm)
            return;

        if (sender is not Border rowRoot)
            return;

        if (rowRoot.DataContext is not TrackRowViewModel row)
            return;

        await vm.RowTappedCommand.ExecuteAsync(row);

        // stop ListBox selection from eating the event / causing oddities
        e.Handled = true;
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
}