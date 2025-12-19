namespace JF91.Stupify.App.Core.DTOs.Favorite;


public sealed class FavoriteTrackDto
{
    public int TrackId { get; set; }
    public DateTimeOffset FavoritedAt { get; set; }

    public string Title { get; set; } = default!;
    public string Artist { get; set; } = default!;
    public string Album { get; set; } = default!;
    public string Genre { get; set; } = default!;
    public int Year { get; set; }

    public int DurationSeconds { get; set; }
}