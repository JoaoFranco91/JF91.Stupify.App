namespace JF91.Stupify.App.Core.DTOs.Favorite;

public class FavoriteListRequestDto
{
    public string? SortBy { get; set; }  // createdAt, title, artist, album, year
    public string? SortDir { get; set; } // asc | desc
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 50;
}