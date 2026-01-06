using JF91.Stupify.App.Core.DTOs.Playlist;
using JF91.Stupify.App.Core.DTOs.Playlist.Sharing;
using JF91.Stupify.App.Core.DTOs.Track;
using JF91.Stupify.App.Core.Models;

namespace JF91.Stupify.App.Core.Abstractions.Playlist;

public interface IPlaylistsApi
{
    Task<ServiceResponse<List<PlaylistDto>>> MyAsync(MyPlaylistsRequestDto request, CancellationToken ct = default);
    Task<ServiceResponse<PlaylistDetailsDto>> GetByIdAsync(int id, CancellationToken ct = default);
    
    Task<ServiceResponse<bool>> AddTrackAsync(int playlistId, int trackId, CancellationToken ct = default);
    Task<ServiceResponse<bool>> RemoveTrackAsync(int playlistId, int trackId, CancellationToken ct = default);
    Task<ServiceResponse<bool>> ReorderAsync(int playlistId, List<int> orderedTrackIds, CancellationToken ct = default);
    Task<ServiceResponse<IReadOnlyCollection<TrackDto>>> TracksAsync(PlaylistTracksListRequestDto request, CancellationToken ct);
    Task<ServiceResponse<IReadOnlyCollection<int>>> GetTrackIdsForPlaylists(TracksForPlaylistsRequestDto request, CancellationToken ct = default);
    
    Task<ServiceResponse<PlaylistDto>> CreateAsync(PlaylistCreateRequestDto request, CancellationToken ct = default);
    Task<ServiceResponse<PlaylistDto>> UpdateAsync(PlaylistUpdateRequestDto request, CancellationToken ct = default);
    Task<ServiceResponse<bool>> DeleteAsync(int id, CancellationToken ct = default);
    
    Task<ServiceResponse<List<PlaylistMemberDto>>> MembersAsync(PlaylistMembersRequestDto req, CancellationToken ct = default);
    Task<ServiceResponse<bool>> InviteByEmailAsync(AddPlaylistMemberRequestDto req, CancellationToken ct = default);
    Task<ServiceResponse<List<PlaylistInviteDto>>> GetMyInvitesAsync(MyInvitesRequestDto request, CancellationToken ct = default);
    Task<ServiceResponse<int>> GetMyInvitesCountAsync(CancellationToken ct = default);
    Task<ServiceResponse<bool>> ReplyInviteAsync(RespondPlaylistInviteRequestDto request, CancellationToken ct = default);
    Task<ServiceResponse<bool>> UpdateMemberAsync(UpdatePlaylistMemberRequestDto req, CancellationToken ct = default);
    Task<ServiceResponse<bool>> RemoveMemberAsync(DeletePlaylistMemberRequestDto req, CancellationToken ct = default);
    Task<ServiceResponse<bool>> LeaveAsync(LeavePlaylistRequestDto request, CancellationToken ct = default);
    
    Task<ServiceResponse<SharePlaylistTokenResponseDto>> CreateShareTokenAsync(int playlistId, CancellationToken ct = default);
    Task<ServiceResponse<JoinPlaylistByTokenResponseDto>> JoinByTokenAsync(int playlistId, SharePlaylistRequestDto request, CancellationToken ct = default);
}