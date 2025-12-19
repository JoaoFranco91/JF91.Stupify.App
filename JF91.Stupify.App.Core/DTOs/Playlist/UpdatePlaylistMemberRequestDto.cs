namespace JF91.Stupify.App.Core.DTOs.Playlist;

public class UpdatePlaylistMemberRequestDto
{
    public int PlaylistId { get; set; }
    public int UserId { get; set; }
    public bool CanManage { get; set; }
}