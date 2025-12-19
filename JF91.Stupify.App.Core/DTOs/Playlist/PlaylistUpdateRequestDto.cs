namespace JF91.Stupify.App.Core.DTOs.Playlist;

public class PlaylistUpdateRequestDto
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string? Description { get; set; }
    public bool IsPublic { get; set; }
}