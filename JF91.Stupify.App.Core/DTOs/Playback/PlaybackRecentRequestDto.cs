using System.ComponentModel.DataAnnotations;

namespace JF91.Stupify.App.Core.DTOs.Playback;

public class PlaybackRecentRequestDto
{
    public string? SortBy { get; set; } = "title";
    public string? SortDir { get; set; } = "asc";
    
    [Range(1, int.MaxValue)]
    public int Page { get; set; } = 1;

    [Range(1, 200)]
    public int PageSize { get; set; } = 50;
}