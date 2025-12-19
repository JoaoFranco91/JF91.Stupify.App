namespace JF91.Stupify.App.Core.DTOs.Playlist;

public class PlaylistCreateRequestDto
{
    public string Name { get; set; } = "";
    public string? Description { get; set; }
    public bool IsPublic { get; set; }
}