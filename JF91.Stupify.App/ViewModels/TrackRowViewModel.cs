using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JF91.Stupify.App.Core.Abstractions.Favorite;
using JF91.Stupify.App.Core.Abstractions.Navigation;
using JF91.Stupify.App.Core.Abstractions.Playback;
using JF91.Stupify.App.Core.DTOs.Track;

namespace JF91.Stupify.App.ViewModels;

public sealed partial class TrackRowViewModel : ViewModelBase
{
    private readonly IFavoritesApi _fav;

    public TrackDto Track { get; }

    [ObservableProperty] private bool _isFavorite;
    [ObservableProperty] private bool _isBusy;

    public TrackRowViewModel(TrackDto track, IFavoritesApi fav)
    {
        Track = track;
        _fav = fav;
    }

    public async Task LoadFavoriteAsync(CancellationToken ct = default)
    {
        try
        {
            var r = await _fav.IsFavoriteAsync(Track.Id, ct);
            if (r.Success && r.Data != null)
                IsFavorite = r.Data.IsFavorite;
        }
        catch
        {
            // swallow: row should never crash UI
        }
    }

    [RelayCommand]
    private async Task ToggleFavoriteAsync(CancellationToken ct = default)
    {
        if (IsBusy) return;

        IsBusy = true;
        try
        {
            var r = await _fav.ToggleAsync(Track.Id, ct);
            if (r.Success && r.Data != null)
                IsFavorite = r.Data.IsFavorite;
        }
        finally
        {
            IsBusy = false;
        }
    }
}
