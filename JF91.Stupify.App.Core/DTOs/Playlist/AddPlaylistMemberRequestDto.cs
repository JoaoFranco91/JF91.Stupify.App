namespace JF91.Stupify.App.Core.DTOs.Playlist;

public class AddPlaylistMemberRequestDto
{
    public int PlaylistId { get; set; }
    public string Email { get; set; }
    public bool CanManage { get; set; }
}