using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using JF91.Stupify.App.ViewModels;

namespace JF91.Stupify.App.Views;

public partial class ShellView : UserControl
{
    private bool _addToPlaylistSheetLoadMoreInFlight;
    private bool _addToPlaylistModalLoadMoreInFlight;
    private bool _invitesLoadMoreInFlight;
    private bool _trackSearchLoadMoreInFlight;
    private bool _membersLoadMoreInFlight;
    
    public ShellView()
    {
        InitializeComponent();
        
        // Make mini seek behave like the main player slider:
        // - Begin seek on press
        // - Commit on release
        MiniSeekSlider.AddHandler(PointerPressedEvent, OnMiniSeekPressed, RoutingStrategies.Tunnel);
        MiniSeekSlider.AddHandler(PointerReleasedEvent, OnMiniSeekReleased, RoutingStrategies.Tunnel);
        
        // ✅ Add-to-playlist sheet: infinite scroll
        AddToPlaylistSheetList.AddHandler(ScrollViewer.ScrollChangedEvent, OnAddToPlaylistSheetScrollChanged, RoutingStrategies.Bubble);
        AddToPlaylistModalList.AddHandler(ScrollViewer.ScrollChangedEvent, OnAddToPlaylistModalScrollChanged, RoutingStrategies.Bubble);

        PlaylistInvitesSheetList.AddHandler(ScrollViewer.ScrollChangedEvent, OnInvitesSheetScrollChanged, RoutingStrategies.Bubble);
        
        AddTrackToPlaylistList.AddHandler(ScrollViewer.ScrollChangedEvent, OnTrackSearchSheetScrollChanged, RoutingStrategies.Bubble);

        PlaylistMembersList.AddHandler(ScrollViewer.ScrollChangedEvent, OnMembersSheetScrollChanged, RoutingStrategies.Bubble);
        
        this.AddHandler(KeyDownEvent, OnShellKeyDown, RoutingStrategies.Tunnel);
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
    
    private async void OnAddToPlaylistSheetScrollChanged(object? sender, ScrollChangedEventArgs e)
    {
        if (DataContext is not ShellViewModel shell) return;
        if (!shell.IsAddToPlaylistSheetPresented) return;
        if (e.Source is not ScrollViewer sv) return;

        const double thresholdPx = 120;
        var distanceToBottom = sv.Extent.Height - (sv.Offset.Y + sv.Viewport.Height);
        if (distanceToBottom > thresholdPx) return;
        
        if (_addToPlaylistSheetLoadMoreInFlight) return;
        if (shell.AddToPlaylist.IsLoadingMore || shell.AddToPlaylist.IsBusy) return;

        _addToPlaylistSheetLoadMoreInFlight = true;
        try
        {
            await shell.AddToPlaylist.LoadMoreAsync();
        }
        finally
        {
            _addToPlaylistSheetLoadMoreInFlight = false;
        }
    }
    
    private async void OnAddToPlaylistModalScrollChanged(object? sender, ScrollChangedEventArgs e)
    {
        if (DataContext is not ShellViewModel shell) return;
        if (!shell.AddToPlaylist.IsModalOpen) return;
        if (e.Source is not ScrollViewer sv) return;

        const double thresholdPx = 120;
        var distanceToBottom = sv.Extent.Height - (sv.Offset.Y + sv.Viewport.Height);
        if (distanceToBottom > thresholdPx) return;

        if (_addToPlaylistModalLoadMoreInFlight) return;
        if (shell.AddToPlaylist.IsLoadingMore || shell.AddToPlaylist.IsBusy) return;

        _addToPlaylistModalLoadMoreInFlight = true;
        try
        {
            await shell.AddToPlaylist.LoadMoreAsync();
        }
        finally
        {
            _addToPlaylistModalLoadMoreInFlight = false;
        }
    }
    
    private async void OnInvitesSheetScrollChanged(object? sender, ScrollChangedEventArgs e)
    {
        if (DataContext is not ShellViewModel shell) return;

        // Only when sheet is visible
        if (!shell.IsInvitesSheetPresented) return;

        if (e.Source is not ScrollViewer sv) return;

        const double thresholdPx = 120;
        var distanceToBottom = sv.Extent.Height - (sv.Offset.Y + sv.Viewport.Height);

        if (distanceToBottom > thresholdPx) return;

        // Avoid spam while awaiting (ScrollChanged can fire a LOT)
        if (_invitesLoadMoreInFlight) return;

        // Don’t try while already paging / busy
        if (shell.PlaylistInvites.IsLoadingMore || shell.PlaylistInvites.IsBusy) return;

        _invitesLoadMoreInFlight = true;
        try
        {
            await shell.PlaylistInvites.LoadMoreAsync();
        }
        finally
        {
            _invitesLoadMoreInFlight = false;
        }
    }
    
    private async void OnTrackSearchSheetScrollChanged(object? sender, ScrollChangedEventArgs e)
    {
        if (DataContext is not ShellViewModel shell) return;

        // sheet must be visible and details must exist
        if (!shell.IsTrackSearchSheetPresented) return;
        if (shell.PlaylistDetails?.Search is null) return;

        if (e.Source is not ScrollViewer sv) return;

        const double thresholdPx = 120;
        var distanceToBottom = sv.Extent.Height - (sv.Offset.Y + sv.Viewport.Height);
        if (distanceToBottom > thresholdPx) return;

        if (_trackSearchLoadMoreInFlight) return;

        var search = shell.PlaylistDetails.Search;

        // don't spam while busy/paging
        if (search.IsBusy || search.IsLoadingMore) return;

        _trackSearchLoadMoreInFlight = true;
        try
        {
            await search.LoadMoreAsync();
        }
        finally
        {
            _trackSearchLoadMoreInFlight = false;
        }
    }
    
    private async void OnMembersSheetScrollChanged(object? sender, ScrollChangedEventArgs e)
    {
        if (DataContext is not ShellViewModel shell) return;

        // Only when sheet is visible and details exist
        if (!shell.IsMembersSheetPresented) return;
        if (shell.PlaylistDetails?.Members is null) return;

        if (e.Source is not ScrollViewer sv) return;

        const double thresholdPx = 120;
        var distanceToBottom = sv.Extent.Height - (sv.Offset.Y + sv.Viewport.Height);
        if (distanceToBottom > thresholdPx) return;

        if (_membersLoadMoreInFlight) return;

        var members = shell.PlaylistDetails.Members;

        // Don’t spam while already busy/paging
        if (members.IsBusy || members.IsLoadingMore) return;

        _membersLoadMoreInFlight = true;
        try
        {
            await members.LoadMoreAsync();
        }
        finally
        {
            _membersLoadMoreInFlight = false;
        }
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
    
    private void OnInvitesBackdropPressed(object? sender, PointerPressedEventArgs e)
    {
        if (DataContext is ShellViewModel vm)
        {
            vm.CloseInvitesSheetCommand.Execute(null);
            e.Handled = true;
        }
    }
    
    private void OnCreatePlaylistSheetBackdropPressed(object? sender, PointerPressedEventArgs e)
    {
        if (DataContext is ShellViewModel vm)
        {
            vm.CloseCreatePlaylistSheetCommand.Execute(null);
            e.Handled = true;
        }
    }
    
    private void OnTrackSearchSheetBackdropPressed(object? sender, PointerPressedEventArgs e)
    {
        if (DataContext is ShellViewModel vm)
        {
            vm.CloseTrackSearchSheetCommand.Execute(null);
            e.Handled = true;
        }
    }

    private void OnMembersSheetBackdropPressed(object? sender, PointerPressedEventArgs e)
    {
        if (DataContext is ShellViewModel vm)
        {
            vm.CloseMembersSheetCommand.Execute(null);
            e.Handled = true;
        }
    }
    
    private void OnExitAppSheetBackdropPressed(object? sender, PointerPressedEventArgs e)
    {
        if (DataContext is ShellViewModel vm)
        {
            vm.CloseExitAppSheetCommand.Execute(null);
            e.Handled = true;
        }
    }

    private void OnModalCardPressed(object? sender, PointerPressedEventArgs e)
    {
        e.Handled = true; // prevent backdrop close when clicking inside the card
    }
    
    private void OnTrackSearchQueryKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;

        // Prevent “ding” / default handling
        e.Handled = true;

        if (DataContext is not ShellViewModel shell) return;
        
        if (string.IsNullOrWhiteSpace(shell.PlaylistDetails?.Search?.Query)) return;

        // Execute the Search command
        var cmd = shell.PlaylistDetails?.Search?.SearchCommand;
        if (cmd?.CanExecute(null) == true)
            cmd.Execute(null);
    }
    
    private void OnShellKeyDown(object? sender, KeyEventArgs e)
    {
        // Most common mapping on Android is Escape; some devices map BrowserBack
        if (e.Key != Key.Escape && e.Key != Key.BrowserBack)
            return;

        e.Handled = true;

        if (DataContext is ShellViewModel shell)
            shell.HandleSystemBack();
    }
}