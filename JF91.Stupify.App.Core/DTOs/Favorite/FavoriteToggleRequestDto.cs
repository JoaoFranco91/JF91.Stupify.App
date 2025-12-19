using System.ComponentModel.DataAnnotations;

namespace JF91.Stupify.App.Core.DTOs.Favorite;

public sealed class FavoriteToggleRequestDto
{
    [Range(1, int.MaxValue)]
    public int TrackId { get; set; }
}