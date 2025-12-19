using System;
using System.Threading.Tasks;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JF91.Stupify.App.Core.Abstractions.Navigation;
using JF91.Stupify.App.Core.Abstractions.Playback;
using JF91.Stupify.App.Services;

namespace JF91.Stupify.App.ViewModels;

public enum ShellTab
{
    Library,
    Recent,
    Favorites,
    Playlists,
    UpNext,
    Profile
}

public sealed partial class ShellViewModel : ViewModelBase
{
    private readonly AuthSession _session;
    private readonly INavigationService _nav;
    public IPlaybackEngine Player { get; }
    public LibraryViewModel Library { get; }
    public RecentViewModel Recent { get; }
    public FavoritesViewModel Favorites { get; }
    public PlaylistsViewModel Playlists { get; }
    public NowPlayingViewModel NowPlaying { get; }
    public UpNextViewModel UpNext { get; }
    public ProfileViewModel Profile { get; }
    public AddToPlaylistOverlayViewModel AddToPlaylist { get; }
    
    [ObservableProperty] private ShellTab _selectedTab = ShellTab.Library;
    
    public object CurrentTabViewModel => SelectedTab switch
    {
        ShellTab.Library => Library,
        ShellTab.Recent => Recent,
        ShellTab.Favorites => Favorites,
        ShellTab.Playlists => Playlists,
        ShellTab.UpNext     => UpNext,
        ShellTab.Profile   => Profile,
        _ => Library
    };

    partial void OnSelectedTabChanged(ShellTab value)
        => OnPropertyChanged(nameof(CurrentTabViewModel));

    public string Title => "Stupify";
    public string? UserEmail => _session.CurrentUser?.Email;

    public ShellViewModel
    (
        AuthSession session, 
        INavigationService nav, 
        IPlaybackEngine player, 
        LibraryViewModel library,
        RecentViewModel recent,
        FavoritesViewModel favorites,
        PlaylistsViewModel playlists,
        NowPlayingViewModel nowPlaying,
        UpNextViewModel upNext,
        ProfileViewModel profile,
        AddToPlaylistOverlayViewModel addToPlaylist
    )
    {
        _session = session;
        _nav = nav;
        Player = player;
        Library = library;
        Recent = recent;
        Favorites = favorites;
        Playlists = playlists;
        NowPlaying = nowPlaying;
        UpNext = upNext;
        Profile = profile;
        AddToPlaylist = addToPlaylist;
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
                await Library.EnsureLoadedAsync();
                await Favorites.EnsureLoadedAsync();
                await Recent.EnsureLoadedAsync();
                await Playlists.EnsureLoadedAsync();
                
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
}
