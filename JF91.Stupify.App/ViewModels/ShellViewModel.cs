using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JF91.Stupify.App.Core.Abstractions.Navigation;
using JF91.Stupify.App.Core.Abstractions.Playback;
using JF91.Stupify.App.Core.Abstractions.Playlist;
using JF91.Stupify.App.Core.Abstractions.Sharing;
using JF91.Stupify.App.Core.Abstractions.Shell;
using JF91.Stupify.App.Core.DTOs.Track;
using JF91.Stupify.App.Core.Enums;
using JF91.Stupify.App.Core.Models;
using JF91.Stupify.App.Services;
using Microsoft.Extensions.DependencyInjection;

namespace JF91.Stupify.App.ViewModels;

public enum ShellTab
{
    Library,
    Recent,
    Favorites,
    Playlists,
    UpNext,
    Profile,
    PlaylistDetails,
    TrackDetails
}

public sealed partial class ShellViewModel : ViewModelBase, IShellNavigator
{
    private readonly IServiceProvider _sp;
    private readonly AuthSession _session;
    private readonly INavigationService _nav;
    private readonly PlayerViewModel _playerVm;
    private readonly PlaybackSettingsSync _playbackSettingsSync;
    private readonly IPlaylistTrackMembership _playlistMembership;
    private readonly IMyPlaylistsState _myPlaylistsState;

    public IPlaybackEngine Player { get; }
    public NowPlayingViewModel NowPlaying { get; }
    public AddToPlaylistOverlayViewModel AddToPlaylist { get; }
    public CreatePlaylistOverlayViewModel CreatePlaylist { get; }
    
    // Lazy cached tab VMs (created after shell exists → no DI cycle)
    private LibraryViewModel? _library;
    private RecentViewModel? _recent;
    private FavoritesViewModel? _favorites;
    private PlaylistsViewModel? _playlists;
    private UpNextViewModel? _upNext;
    private ProfileViewModel? _profile;
    private PlaylistDetailsViewModel? _playlistDetails;
    private TrackDetailsViewModel? _trackDetails;
    
    public LibraryViewModel Library => _library ??= _sp.GetRequiredService<LibraryViewModel>();
    public RecentViewModel Recent => _recent ??= _sp.GetRequiredService<RecentViewModel>();
    public FavoritesViewModel Favorites => _favorites ??= _sp.GetRequiredService<FavoritesViewModel>();
    public PlaylistsViewModel Playlists => _playlists ??= _sp.GetRequiredService<PlaylistsViewModel>();
    public UpNextViewModel UpNext => _upNext ??= _sp.GetRequiredService<UpNextViewModel>();
    public ProfileViewModel Profile => _profile ??= _sp.GetRequiredService<ProfileViewModel>();
    public PlaylistDetailsViewModel PlaylistDetails => _playlistDetails ??= _sp.GetRequiredService<PlaylistDetailsViewModel>();
    public TrackDetailsViewModel TrackDetails => _trackDetails ??= _sp.GetRequiredService<TrackDetailsViewModel>();
    
    [ObservableProperty] private ShellTab _selectedTab = ShellTab.Playlists;
    
    // Player sheet state emitters
    [ObservableProperty] private bool _isPlayerSheetPresented; // in tree
    [ObservableProperty] private bool _isPlayerSheetExpanded;  // animated open/closed
    [ObservableProperty] private double _playerSheetBackdropOpacity; // fades backdrop
    
    // Add to playlist sheet state emitters
    [ObservableProperty] private bool _isAddToPlaylistSheetPresented;
    [ObservableProperty] private bool _isAddToPlaylistSheetExpanded;
    [ObservableProperty] private double _addToPlaylistSheetBackdropOpacity;
    
    // Player sheet state properties
    public PlayerViewModel PlayerSheet => _playerVm;
    public double PlayerSheetHiddenOffset => 420;
    public string PlayerSheetTransform => IsPlayerSheetExpanded 
        ? "translate(0,0)" 
        : $"translate(0,{PlayerSheetHiddenOffset})";
    
    // Add to playlist sheet state properties   
    public double AddToPlaylistSheetHiddenOffset => 520;
    public string AddToPlaylistSheetTransform => IsAddToPlaylistSheetExpanded
        ? "translate(0,0)"
        : $"translate(0,{AddToPlaylistSheetHiddenOffset})";
    
    // Track last "normal tab" so Details can go back
    private ShellTab _lastNonDetailsTab = ShellTab.Playlists;
    
    public object CurrentTabViewModel => SelectedTab switch
    {
        ShellTab.Library => Library,
        ShellTab.Recent => Recent,
        ShellTab.Favorites => Favorites,
        ShellTab.Playlists => Playlists,
        ShellTab.UpNext => UpNext,
        ShellTab.Profile => Profile,
        ShellTab.PlaylistDetails => PlaylistDetails,
        ShellTab.TrackDetails => TrackDetails,
        _ => Library
    };

    partial void OnSelectedTabChanged(ShellTab value)
    {
        if (value is not ShellTab.PlaylistDetails and not ShellTab.TrackDetails)
            _lastNonDetailsTab = value;

        OnPropertyChanged(nameof(CurrentTabViewModel));
    }

    public ShellViewModel
    (
        IServiceProvider sp,
        AuthSession session, 
        INavigationService nav, 
        PlayerViewModel playerVm,
        IPlaybackEngine player, 
        PlaybackSettingsSync playbackSettingsSync,
        IPlaylistTrackMembership playlistMembership,
        IMyPlaylistsState myPlaylistsState,
        NowPlayingViewModel nowPlaying,
        AddToPlaylistOverlayViewModel addToPlaylist,
        CreatePlaylistOverlayViewModel createPlaylist
    )
    {
        _sp = sp;
        _session = session;
        _nav = nav;
        _playerVm = playerVm;
        _playbackSettingsSync = playbackSettingsSync;
        _playlistMembership = playlistMembership;
        _myPlaylistsState = myPlaylistsState;

        Player = player;
        NowPlaying = nowPlaying;
        AddToPlaylist = addToPlaylist;
        CreatePlaylist = createPlaylist;
        
        AddToPlaylist.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(AddToPlaylistOverlayViewModel.IsOpen)
             or nameof(AddToPlaylistOverlayViewModel.Presentation))
            {
                var wantsSheet = AddToPlaylist.IsOpen
                                 && AddToPlaylist.Presentation == OverlayPresentation.Sheet;

                if (wantsSheet)
                {
                    OpenAddToPlaylistSheetInternal();
                }
                else if (IsAddToPlaylistSheetPresented)
                {
                    CloseAddToPlaylistSheetInternal();
                }
            }
        };

    }
    
    public async Task OpenPlaylistDetailsAsync(int playlistId, string? token = null, CancellationToken ct = default)
    {
        if (SelectedTab is not ShellTab.PlaylistDetails and not ShellTab.TrackDetails)
            _lastNonDetailsTab = SelectedTab;

        // create a fresh details VM each time (prevents stale state)
        var vm = _sp.GetRequiredService<PlaylistDetailsViewModel>();
        vm.RequestClose = CloseDetails;

        _playlistDetails = vm;

        // switch tab (triggers UI to show details)
        SelectedTab = ShellTab.PlaylistDetails;

        // initialize/load
        await vm.InitializeAsync(new PlaylistDetailsNav(playlistId, token), ct);
    }
    
    public async Task OpenTrackDetailsAsync(int trackId, CancellationToken ct = default)
    {
        if (SelectedTab is not ShellTab.PlaylistDetails and not ShellTab.TrackDetails)
            _lastNonDetailsTab = SelectedTab;

        var vm = _sp.GetRequiredService<TrackDetailsViewModel>();
        vm.RequestClose = CloseDetails;

        _trackDetails = vm;

        SelectedTab = ShellTab.TrackDetails;

        await vm.InitializeAsync(new TrackDetailsNav(trackId), ct);
    }

    public void CloseDetails()
    {
        // Return to previous non-details tab
        SelectedTab = _lastNonDetailsTab;
    }

    [RelayCommand]
    private void BackFromDetails()
    {
        CloseDetails();
    }

    [RelayCommand]
    private async Task LogoutAsync()
    {
        await _session.LogoutAsync();
        _nav.NavigateTo<LoginViewModel>();
    }
    
    [RelayCommand]
    private Task PlayerToggleAsync() => Player.TogglePauseAsync();
    
    // convenience tab commands
    [RelayCommand] private void GoRecent() => SelectedTab = ShellTab.Recent;
    [RelayCommand] private void GoLibrary() => SelectedTab = ShellTab.Library;
    [RelayCommand] private void GoFavorites() => SelectedTab = ShellTab.Favorites;
    [RelayCommand] private void GoPlaylists() => SelectedTab = ShellTab.Playlists;
    [RelayCommand] private void GoUpNext() => SelectedTab = ShellTab.UpNext;
    
    [RelayCommand] private async Task GoProfileAsync()
    {
        SelectedTab = ShellTab.Profile;
        await Profile.EnsureLoadedAsync(); // load on demand
    }
    
    [RelayCommand]
    private void OpenPlayerSheet()
    {
        var t = Player.Current;
        if (t != null)
        {
            _playerVm.ShowBack = false;
            _playerVm.SetTrack(t);
        }

        // 1) Put overlay in the tree, but start CLOSED (offscreen)
        IsPlayerSheetPresented = true;
        IsPlayerSheetExpanded = false;
        PlayerSheetBackdropOpacity = 0;

        // 2) Next UI tick -> expand (this is what triggers the transition)
        Dispatcher.UIThread.Post(() =>
        {
            IsPlayerSheetExpanded = true;
            PlayerSheetBackdropOpacity = 1;
        }, DispatcherPriority.Background);
    }

    [RelayCommand]
    private void ClosePlayerSheet()
    {
        // 1) animate down + fade backdrop
        IsPlayerSheetExpanded = false;
        PlayerSheetBackdropOpacity = 0;

        // 2) remove from tree after animation
        _ = Dispatcher.UIThread.InvokeAsync(async () =>
        {
            await Task.Delay(180);
            IsPlayerSheetPresented = false;
        });
    }
    
    [RelayCommand]
    private void CloseAddToPlaylistSheet()
    {
        // Close the overlay VM (keeps your existing flow)
        AddToPlaylist.CloseCommand.Execute(null);
        // Sheet will animate down via IsOpen=false listener above
    }
    
    private bool _started;
    public void Start()
    {
        if (_started) return;
        _started = true;

        // Schedule after UI settles, avoids any early lifecycle weirdness
        Dispatcher.UIThread.Post(async () =>
        {
            try
            {
                // NEW: load persisted playback settings
                await _playbackSettingsSync.InitializeAsync();
                
                await Library.EnsureLoadedAsync();
                await Favorites.EnsureLoadedAsync();
                await Recent.EnsureLoadedAsync();
                await Playlists.EnsureLoadedAsync();
                
                var playlistIds = Playlists.Items.Select(p => p.Id).ToList();
                _myPlaylistsState.Set(playlistIds);
                await _playlistMembership.RefreshAsync(playlistIds);
                
                // ✅ After shell init: open pending deep link if any
                await _sp.GetRequiredService<IDeepLinkRouter>().TryProcessPendingAsync();
                
                // For later
                // await Task.WhenAll(
                //     Library.LoadAsync(),
                //     Favorites.LoadAsync(),
                //     Recent.EnsureLoadedAsync()
                // );
            }
            catch (Exception ex)
            {
                // optional: surface error in UI later
                System.Diagnostics.Debug.WriteLine(ex);
            }
        }, DispatcherPriority.Background);
    }
    
    private void OpenAddToPlaylistSheetInternal()
    {
        // 1) Put overlay in the tree (but start CLOSED)
        IsAddToPlaylistSheetPresented = true;
        IsAddToPlaylistSheetExpanded = false;
        AddToPlaylistSheetBackdropOpacity = 0;

        // 2) Next UI tick -> expand (animates up)
        Dispatcher.UIThread.Post(() =>
        {
            IsAddToPlaylistSheetExpanded = true;
            AddToPlaylistSheetBackdropOpacity = 1;
        }, DispatcherPriority.Background);
    }

    private void CloseAddToPlaylistSheetInternal()
    {
        // animate down + fade
        IsAddToPlaylistSheetExpanded = false;
        AddToPlaylistSheetBackdropOpacity = 0;

        _ = Dispatcher.UIThread.InvokeAsync(async () =>
        {
            await Task.Delay(180);
            IsAddToPlaylistSheetPresented = false;
        });
    }
    
    partial void OnIsPlayerSheetExpandedChanged(bool value)
        => OnPropertyChanged(nameof(PlayerSheetTransform));
    
    partial void OnIsAddToPlaylistSheetExpandedChanged(bool value)
        => OnPropertyChanged(nameof(AddToPlaylistSheetTransform));
}
