namespace JF91.Stupify.App.Core.Abstractions.Favorite;

public interface IFavoritesRefreshBus
{
    event Action<long, bool>? FavoriteChanged; // trackId, isFavorite
    void PublishFavoriteChanged(long trackId, bool isFavorite);
}
