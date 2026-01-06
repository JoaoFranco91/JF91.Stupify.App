using System.ComponentModel.DataAnnotations;

namespace JF91.Stupify.App.Core.DTOs.Playlist;

public class PlaylistTracksListRequestDto
{
    public int PlaylistId { get; set; }
    
    [Range(1, int.MaxValue)]
    public int Page { get; set; } = 1;

    [Range(1, 200)]
    public int PageSize { get; set; } = 50;
}