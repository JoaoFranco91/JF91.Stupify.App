using System;
using JF91.Stupify.App.Core.Abstractions.Favorite;

namespace JF91.Stupify.App.Services;

public sealed class FavoritesRefreshBus : IFavoritesRefreshBus
{
    public event Action<long, bool>? FavoriteChanged;

    public void PublishFavoriteChanged(long trackId, bool isFavorite)
        => FavoriteChanged?.Invoke(trackId, isFavorite);
}
