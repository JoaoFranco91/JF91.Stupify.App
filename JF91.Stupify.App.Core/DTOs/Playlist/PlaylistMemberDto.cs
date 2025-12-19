namespace JF91.Stupify.App.Core.DTOs.Playlist;

public class PlaylistMemberDto
{
    public int UserId { get; set; }
    public string? Name { get; set; }
    public string? Email { get; set; }
    public bool CanManage { get; set; }
    public bool IsOwner { get; set; }
    
    // computed client-side
    public bool IsMe { get; set; }  
    public bool CanBeRemoved { get; set; }
    public bool CanBePermissionEdited { get; set; }
}