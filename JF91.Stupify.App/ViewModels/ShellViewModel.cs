using System;
using System.ComponentModel;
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
    private PropertyChangedEventHandler? _addToPlaylistHandler;
    private PropertyChangedEventHandler? _playlistDetailsOverlaysHandler;

    public IPlaybackEngine Player { get; }
    public NowPlayingViewModel NowPlaying { get; }
    public AddToPlaylistOverlayViewModel AddToPlaylist { get; }
    public CreatePlaylistOverlayViewModel CreatePlaylist { get; }
    public PlaylistInvitesOverlayViewModel PlaylistInvites { get; }
    
    // Lazy cached tab VMs (created after shell exists → no DI cycle)
    private LibraryViewModel? _library;
    private RecentViewModel? _recent;
    private FavoritesViewModel? _favorites;
    private PlaylistsViewModel? _playlists;
    private UpNextViewModel? _upNext;
    private ProfileViewModel? _profile;
    private PlaylistDetailsViewModel? _playlistDetails;
    private TrackDetailsViewModel? _trackDetails;
    private ExitAppOverlayViewModel _exitApp;
    
    //public PlaylistDetailsViewModel? PlaylistDetailsCurrent => _playlistDetails;
    
    public LibraryViewModel Library => _library ??= _sp.GetRequiredService<LibraryViewModel>();
    public RecentViewModel Recent => _recent ??= _sp.GetRequiredService<RecentViewModel>();
    public FavoritesViewModel Favorites => _favorites ??= _sp.GetRequiredService<FavoritesViewModel>();
    public PlaylistsViewModel Playlists => _playlists ??= _sp.GetRequiredService<PlaylistsViewModel>();
    public UpNextViewModel UpNext => _upNext ??= _sp.GetRequiredService<UpNextViewModel>();
    public ProfileViewModel Profile => _profile ??= _sp.GetRequiredService<ProfileViewModel>();
    public PlaylistDetailsViewModel? PlaylistDetails => _playlistDetails;
    public TrackDetailsViewModel? TrackDetails => _trackDetails;
    public ExitAppOverlayViewModel ExitApp => _exitApp;
    
    [ObservableProperty] private ShellTab _selectedTab = ShellTab.Playlists;
    
    // Player sheet state emitters
    [ObservableProperty] private bool _isPlayerSheetPresented; // in tree
    [ObservableProperty] private bool _isPlayerSheetExpanded;  // animated open/closed
    [ObservableProperty] private double _playerSheetBackdropOpacity; // fades backdrop
    
    // Add to playlist sheet state emitters
    [ObservableProperty] private bool _isAddToPlaylistSheetPresented;
    [ObservableProperty] private bool _isAddToPlaylistSheetExpanded;
    [ObservableProperty] private double _addToPlaylistSheetBackdropOpacity;
    
    // ===== Playlist Invites sheet state emitters =====
    [ObservableProperty] private bool _isInvitesSheetPresented;
    [ObservableProperty] private bool _isInvitesSheetExpanded;
    [ObservableProperty] private double _invitesSheetBackdropOpacity;
    
    // ===== Create playlist sheet state emitters =====
    [ObservableProperty] private bool _isCreatePlaylistSheetPresented;
    [ObservableProperty] private bool _isCreatePlaylistSheetExpanded;
    [ObservableProperty] private double _createPlaylistSheetBackdropOpacity;
    
    // ===== Track search sheet state emitters =====
    [ObservableProperty] private bool _isTrackSearchSheetPresented;
    [ObservableProperty] private bool _isTrackSearchSheetExpanded;
    [ObservableProperty] private double _trackSearchSheetBackdropOpacity;

    // ===== Members sheet state emitters =====
    [ObservableProperty] private bool _isMembersSheetPresented;
    [ObservableProperty] private bool _isMembersSheetExpanded;
    [ObservableProperty] private double _membersSheetBackdropOpacity;
    
    // ===== Exit confirmation overlay state emitters =====
    [ObservableProperty] private bool _isExitAppSheetPresented;
    [ObservableProperty] private bool _isExitAppSheetExpanded;
    [ObservableProperty] private double _exitAppSheetBackdropOpacity;
    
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
    
    // Playlist invites sheet state properties   
    public double InvitesSheetHiddenOffset => 520;
    public string InvitesSheetTransform => IsInvitesSheetExpanded
        ? "translate(0,0)"
        : $"translate(0,{InvitesSheetHiddenOffset})";
    
    // Create playlist sheet state properties   
    public double CreatePlaylistSheetHiddenOffset => 520;
    public string CreatePlaylistSheetTransform => IsCreatePlaylistSheetExpanded
        ? "translate(0,0)"
        : $"translate(0,{CreatePlaylistSheetHiddenOffset})";
    
    // Track search sheet state properties   
    public double TrackSearchSheetHiddenOffset => 520;
    public string TrackSearchSheetTransform => IsTrackSearchSheetExpanded
        ? "translate(0,0)"
        : $"translate(0,{TrackSearchSheetHiddenOffset})";

    // Playlist members sheet state properties   
    public double MembersSheetHiddenOffset => 520;
    public string MembersSheetTransform => IsMembersSheetExpanded
        ? "translate(0,0)"
        : $"translate(0,{MembersSheetHiddenOffset})";
    
    public double ExitAppSheetHiddenOffset => 220;
    public string ExitAppSheetTransform => IsExitAppSheetExpanded
        ? "translate(0,0)"
        : $"translate(0,{ExitAppSheetHiddenOffset})";
    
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
        ShellTab.PlaylistDetails => _playlistDetails ?? throw new InvalidOperationException("PlaylistDetails VM is null"),
        ShellTab.TrackDetails    => _trackDetails ?? throw new InvalidOperationException("TrackDetails VM is null"),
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
        CreatePlaylistOverlayViewModel createPlaylist,
        PlaylistInvitesOverlayViewModel playlistInvites,
        ExitAppOverlayViewModel exitApp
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
        PlaylistInvites = playlistInvites;
        _exitApp = exitApp;
        
        _addToPlaylistHandler = (_, e) =>
        {
            if (e.PropertyName is nameof(AddToPlaylistOverlayViewModel.IsOpen)
             or nameof(AddToPlaylistOverlayViewModel.Presentation))
            {
                var wantsSheet = AddToPlaylist.IsOpen
                                 && AddToPlaylist.Presentation == OverlayPresentation.Sheet;

                if (wantsSheet)
                    OpenAddToPlaylistSheetInternal();
                else if (IsAddToPlaylistSheetPresented)
                    CloseAddToPlaylistSheetInternal();
            }
        };
        
        AddToPlaylist.PropertyChanged += _addToPlaylistHandler;
        
        _exitApp.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName != nameof(ExitAppOverlayViewModel.IsOpen)) return;

            if (_exitApp.IsOpen) OpenExitAppSheetInternal();
            else if (IsExitAppSheetPresented) CloseExitAppSheetInternal();
        };
        
        // AddToPlaylist.PropertyChanged += (_, e) =>
        // {
        //     if (e.PropertyName is nameof(AddToPlaylistOverlayViewModel.IsOpen)
        //      or nameof(AddToPlaylistOverlayViewModel.Presentation))
        //     {
        //         var wantsSheet = AddToPlaylist.IsOpen
        //                          && AddToPlaylist.Presentation == OverlayPresentation.Sheet;
        //
        //         if (wantsSheet)
        //         {
        //             OpenAddToPlaylistSheetInternal();
        //         }
        //         else if (IsAddToPlaylistSheetPresented)
        //         {
        //             CloseAddToPlaylistSheetInternal();
        //         }
        //     }
        // };

    }
    
    public async Task OpenPlaylistDetailsAsync(int playlistId, string? token = null, CancellationToken ct = default)
    {
        if (SelectedTab is not ShellTab.PlaylistDetails and not ShellTab.TrackDetails)
            _lastNonDetailsTab = SelectedTab;

        // Detach from previous details instance BEFORE replacing it
        DetachPlaylistDetailsOverlayListeners();

        // Optional: dispose previous details to avoid bus leaks
        DisposeVm(_playlistDetails);
        _playlistDetails = null;

        var vm = _sp.GetRequiredService<PlaylistDetailsViewModel>();
        vm.RequestClose = CloseDetails;

        _playlistDetails = vm;

        OnPropertyChanged(nameof(PlaylistDetails));
        OnPropertyChanged(nameof(CurrentTabViewModel));

        AttachPlaylistDetailsOverlayListeners(vm);

        SelectedTab = ShellTab.PlaylistDetails;

        await vm.InitializeAsync(new PlaylistDetailsNav(playlistId, token), ct);
    }
    
    public async Task OpenTrackDetailsAsync(int trackId, CancellationToken ct = default)
    {
        if (SelectedTab is not ShellTab.PlaylistDetails and not ShellTab.TrackDetails)
            _lastNonDetailsTab = SelectedTab;

        var vm = _sp.GetRequiredService<TrackDetailsViewModel>();
        vm.RequestClose = CloseDetails;

        _trackDetails = vm;
        
        OnPropertyChanged(nameof(CurrentTabViewModel));

        SelectedTab = ShellTab.TrackDetails;

        await vm.InitializeAsync(new TrackDetailsNav(trackId), ct);
    }
    
    public Task OpenInvitesAsync(CancellationToken ct = default) => OpenInvitesSheetAsync(ct);
    
    public Task OpenCreatePlaylistAsync(CancellationToken ct = default) => OpenCreatePlaylistSheetAsync();
    
    public void CloseCreatePlaylist() => CloseCreatePlaylistSheetCommand.Execute(null);

    public void CloseDetails()
    {
        // close any open playlist-details sheets
        if (IsTrackSearchSheetPresented) CloseTrackSearchSheetCommand.Execute(null);
        if (IsMembersSheetPresented) CloseMembersSheetCommand.Execute(null);
        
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
    
    [RelayCommand]
    private void CloseExitAppSheet()
    {
        _exitApp.CloseCommand.Execute(null);
        // animate out
        if (IsExitAppSheetPresented) CloseExitAppSheetInternal();
    }
    
    private void OpenExitAppSheetInternal()
    {
        IsExitAppSheetPresented = true;
        IsExitAppSheetExpanded = false;
        ExitAppSheetBackdropOpacity = 0;

        Dispatcher.UIThread.Post(() =>
        {
            IsExitAppSheetExpanded = true;
            ExitAppSheetBackdropOpacity = 1;
        }, DispatcherPriority.Background);
    }

    private void CloseExitAppSheetInternal()
    {
        IsExitAppSheetExpanded = false;
        ExitAppSheetBackdropOpacity = 0;

        _ = Dispatcher.UIThread.InvokeAsync(async () =>
        {
            await Task.Delay(180);
            IsExitAppSheetPresented = false;
        });
    }
    
    public bool HandleSystemBack()
    {
        // 1) If exit prompt already open -> close it
        if (IsExitAppSheetPresented)
        {
            CloseExitAppSheetCommand.Execute(null);
            return true;
        }

        // 2) Close any open overlays/sheets (top-most priority first)
        if (IsTrackSearchSheetPresented) { CloseTrackSearchSheetCommand.Execute(null); return true; }
        if (IsMembersSheetPresented)     { CloseMembersSheetCommand.Execute(null); return true; }
        if (IsInvitesSheetPresented)     { CloseInvitesSheetCommand.Execute(null); return true; }
        if (IsAddToPlaylistSheetPresented){ CloseAddToPlaylistSheetCommand.Execute(null); return true; }
        if (IsCreatePlaylistSheetPresented){ CloseCreatePlaylistSheetCommand.Execute(null); return true; }
        if (IsPlayerSheetPresented)      { ClosePlayerSheetCommand.Execute(null); return true; }

        // 3) Nothing open -> show exit prompt
        _exitApp.Open();
        return true;
    }
    
    partial void OnIsExitAppSheetExpandedChanged(bool value)
        => OnPropertyChanged(nameof(ExitAppSheetTransform));
    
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
    
    [RelayCommand]
    private async Task OpenInvitesSheetAsync(CancellationToken ct = default)
    {
        // load data first (optional) then show
        await PlaylistInvites.OpenAsync(ct);

        // 1) Put sheet in tree, start closed
        IsInvitesSheetPresented = true;
        IsInvitesSheetExpanded = false;
        InvitesSheetBackdropOpacity = 0;

        // 2) Next tick expand
        Dispatcher.UIThread.Post(() =>
        {
            IsInvitesSheetExpanded = true;
            InvitesSheetBackdropOpacity = 1;
        }, DispatcherPriority.Background);
    }

    [RelayCommand]
    private void CloseInvitesSheet()
    {
        // animate down + fade
        IsInvitesSheetExpanded = false;
        InvitesSheetBackdropOpacity = 0;

        _ = Dispatcher.UIThread.InvokeAsync(async () =>
        {
            await Task.Delay(180);
            IsInvitesSheetPresented = false;

            // keep VM consistent
            PlaylistInvites.CloseCommand.Execute(null);
        });
    }
    
    [RelayCommand]
    private Task OpenCreatePlaylistSheetAsync()
    {
        if (IsPlayerSheetPresented) return Task.CompletedTask;
        
        // reset fields in the playlist tab VM (so sheet opens clean)
        try
        {
            var vm = Playlists;           // ensures VM exists
            vm.Error = null;
            vm.NewName = "";
            vm.NewDescription = "";
            vm.NewIsPublic = false;
        }
        catch
        {
            // ignore — not critical
        }

        IsCreatePlaylistSheetPresented = true;
        IsCreatePlaylistSheetExpanded = false;
        CreatePlaylistSheetBackdropOpacity = 0;

        Dispatcher.UIThread.Post(() =>
        {
            IsCreatePlaylistSheetExpanded = true;
            CreatePlaylistSheetBackdropOpacity = 1;
        }, DispatcherPriority.Background);

        return Task.CompletedTask;
    }

    [RelayCommand]
    private void CloseCreatePlaylistSheet()
    {
        IsCreatePlaylistSheetExpanded = false;
        CreatePlaylistSheetBackdropOpacity = 0;

        _ = Dispatcher.UIThread.InvokeAsync(async () =>
        {
            await Task.Delay(180);
            IsCreatePlaylistSheetPresented = false;
        });
    }
    
    private int _startInFlight;
    public void Start()
    {
        // Prevent concurrent runs, but allow future calls (e.g., after resume)
        if (Interlocked.Exchange(ref _startInFlight, 1) == 1)
            return;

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
            finally
            {
                Interlocked.Exchange(ref _startInFlight, 0);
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
    
    partial void OnIsInvitesSheetExpandedChanged(bool value)
        => OnPropertyChanged(nameof(InvitesSheetTransform));
    
    partial void OnIsCreatePlaylistSheetExpandedChanged(bool value)
        => OnPropertyChanged(nameof(CreatePlaylistSheetTransform));
    
    partial void OnIsTrackSearchSheetExpandedChanged(bool value)
        => OnPropertyChanged(nameof(TrackSearchSheetTransform));

    partial void OnIsMembersSheetExpandedChanged(bool value)
        => OnPropertyChanged(nameof(MembersSheetTransform));

    private void AttachPlaylistDetailsOverlayListeners(PlaylistDetailsViewModel vm)
    {
        _playlistDetailsOverlaysHandler = (sender, e) =>
        {
            if (e.PropertyName != "IsOpen") return;

            if (ReferenceEquals(sender, vm.Search))
            {
                if (vm.Search.IsOpen) OpenTrackSearchSheetInternal();
                else if (IsTrackSearchSheetPresented) CloseTrackSearchSheetInternal();
            }
            else if (ReferenceEquals(sender, vm.Members))
            {
                if (vm.Members.IsOpen) OpenMembersSheetInternal();
                else if (IsMembersSheetPresented) CloseMembersSheetInternal();
            }
        };

        vm.Search.PropertyChanged += _playlistDetailsOverlaysHandler;
        vm.Members.PropertyChanged += _playlistDetailsOverlaysHandler;
    }

    private void DetachPlaylistDetailsOverlayListeners()
    {
        if (_playlistDetails is null || _playlistDetailsOverlaysHandler is null)
            return;

        try { _playlistDetails.Search.PropertyChanged -= _playlistDetailsOverlaysHandler; } catch { }
        try { _playlistDetails.Members.PropertyChanged -= _playlistDetailsOverlaysHandler; } catch { }

        _playlistDetailsOverlaysHandler = null;
    }

    private void OpenTrackSearchSheetInternal()
    {
        IsTrackSearchSheetPresented = true;
        IsTrackSearchSheetExpanded = false;
        TrackSearchSheetBackdropOpacity = 0;

        Dispatcher.UIThread.Post(() =>
        {
            IsTrackSearchSheetExpanded = true;
            TrackSearchSheetBackdropOpacity = 1;
        }, DispatcherPriority.Background);
    }

    private void CloseTrackSearchSheetInternal()
    {
        IsTrackSearchSheetExpanded = false;
        TrackSearchSheetBackdropOpacity = 0;

        _ = Dispatcher.UIThread.InvokeAsync(async () =>
        {
            await Task.Delay(180);
            IsTrackSearchSheetPresented = false;
        });
    }

    private void OpenMembersSheetInternal()
    {
        IsMembersSheetPresented = true;
        IsMembersSheetExpanded = false;
        MembersSheetBackdropOpacity = 0;

        Dispatcher.UIThread.Post(() =>
        {
            IsMembersSheetExpanded = true;
            MembersSheetBackdropOpacity = 1;
        }, DispatcherPriority.Background);
    }

    private void CloseMembersSheetInternal()
    {
        IsMembersSheetExpanded = false;
        MembersSheetBackdropOpacity = 0;

        _ = Dispatcher.UIThread.InvokeAsync(async () =>
        {
            await Task.Delay(180);
            IsMembersSheetPresented = false;
        });
    }

    [RelayCommand]
    private void CloseTrackSearchSheet()
    {
        // close VM (keeps state consistent)
        _playlistDetails?.Search.CloseCommand.Execute(null);
        // sheet will animate down via IsOpen=false handler
    }

    [RelayCommand]
    private void CloseMembersSheet()
    {
        _playlistDetails?.Members.CloseCommand.Execute(null);
    }
    
    public override void Dispose()
    {
        if (_addToPlaylistHandler != null)
            AddToPlaylist.PropertyChanged -= _addToPlaylistHandler;

        // Dispose cached tab VMs so they can unsubscribe from buses, timers, etc.
        DisposeVm(_library);          _library = null;
        DisposeVm(_recent);           _recent = null;
        DisposeVm(_favorites);        _favorites = null;
        DisposeVm(_playlists);        _playlists = null;
        DisposeVm(_upNext);           _upNext = null;
        DisposeVm(_profile);          _profile = null;
        DisposeVm(_playlistDetails);  _playlistDetails = null;
        DisposeVm(_trackDetails);     _trackDetails = null;
        
        DetachPlaylistDetailsOverlayListeners();

        base.Dispose();
    }

    private static void DisposeVm(object? vm)
    {
        if (vm is IDisposable d)
        {
            try { d.Dispose(); }
            catch { }
        }
    }
}
