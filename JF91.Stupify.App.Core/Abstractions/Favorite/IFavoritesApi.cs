using JF91.Stupify.App.Core.DTOs.Favorite;
using JF91.Stupify.App.Core.Models;

namespace JF91.Stupify.App.Core.Abstractions.Favorite;

public interface IFavoritesApi
{
    Task<ServiceResponse<FavoriteStateDto>> ToggleAsync(int trackId, CancellationToken ct = default);
    Task<ServiceResponse<FavoriteStateDto>> IsFavoriteAsync(int trackId, CancellationToken ct = default);
    Task<ServiceResponse<List<FavoriteTrackDto>>> ListAsync(FavoriteListRequestDto request, CancellationToken ct = default);
}