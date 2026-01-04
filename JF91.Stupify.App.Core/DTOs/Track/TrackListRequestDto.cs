using System.ComponentModel.DataAnnotations;

namespace JF91.Stupify.App.Core.DTOs.Track;

public class TrackListRequestDto
{
    public string? Query { get; set; }
    public string? Artist { get; set; }
    public string? Album { get; set; }
    public string? Genre { get; set; }
    public int? Year { get; set; }

    public string? SortBy { get; set; } = "title";
    public string? SortDir { get; set; } = "asc";

    [Range(1, int.MaxValue)]
    public int Page { get; set; } = 1;

    [Range(1, 200)]
    public int PageSize { get; set; } = 50;
}