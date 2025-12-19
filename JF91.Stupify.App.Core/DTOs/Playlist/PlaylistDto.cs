namespace JF91.Stupify.App.Core.DTOs.Playlist;

public class PlaylistDto
{
    public int Id { get; set; }
    public int OwnerUserId { get; set; }

    public string Name { get; set; }
    public string Description { get; set; }
    public bool IsPublic { get; set; }

    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public int TrackCount { get; set; }
    
    public bool IsOwnedByMe { get; set; }
    public bool IsJoined { get; set; }
}