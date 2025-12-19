namespace JF91.Stupify.App.Core.DTOs.Playlist;

public class PlaylistInviteDto
{
    public long InviteId { get; set; }

    public int PlaylistId { get; set; }
    public string PlaylistName { get; set; } = default!;
    public string PlaylistDescription { get; set; } = default!;

    public bool CanManage { get; set; }
    public DateTimeOffset CreatedAt { get; set; }

    public int InvitedByUserId { get; set; }
    public string InvitedByName { get; set; } = default!;
    public string InvitedByEmail { get; set; } = default!;
}