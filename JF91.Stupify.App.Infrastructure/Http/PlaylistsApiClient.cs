using System.Text;
using System.Text.Json;
using JF91.Stupify.App.Core.Abstractions.Playlist;
using JF91.Stupify.App.Core.DTOs.Playlist;
using JF91.Stupify.App.Core.DTOs.Playlist.Sharing;
using JF91.Stupify.App.Core.DTOs.Track;
using JF91.Stupify.App.Core.Models;

namespace JF91.Stupify.App.Infrastructure.Http;

public sealed class PlaylistsApiClient : IPlaylistsApi
{
    private readonly HttpClient _http;
    public PlaylistsApiClient(HttpClient http) => _http = http;

    public Task<ServiceResponse<List<PlaylistDto>>> MyAsync(MyPlaylistsRequestDto request, CancellationToken ct = default)
        => ApiClient.GetAsync<List<PlaylistDto>>(_http, $"api/playlists/my?page={request.Page}&pageSize={request.PageSize}", ct);

    public Task<ServiceResponse<PlaylistDetailsDto>> GetByIdAsync(int id, CancellationToken ct = default)
        => ApiClient.GetAsync<PlaylistDetailsDto>(_http, $"api/playlists/get-by-id?id={id}", ct);
    
    public Task<ServiceResponse<bool>> AddTrackAsync(int playlistId, int trackId, CancellationToken ct = default)
        => ApiClient.PostAsync<bool>(_http, $"api/playlists/add-track?playlistId={playlistId}",
            new AddPlaylistTrackRequestDto { TrackId = trackId }, ct);

    public Task<ServiceResponse<bool>> RemoveTrackAsync(int playlistId, int trackId, CancellationToken ct = default)
        => ApiClient.DeleteAsync<bool>(_http, $"api/playlists/remove-track?playlistId={playlistId}&trackId={trackId}", null, ct);

    public Task<ServiceResponse<bool>> ReorderAsync(int playlistId, List<int> orderedTrackIds, CancellationToken ct = default)
        => ApiClient.PostAsync<bool>(_http, $"api/playlists/reorder?playlistId={playlistId}",
            new ReorderPlaylistTracksRequestDto { OrderedTrackIds = orderedTrackIds }, ct);

    public Task<ServiceResponse<IReadOnlyCollection<TrackDto>>> TracksAsync(PlaylistTracksListRequestDto request, CancellationToken ct)
        => ApiClient.GetAsync<IReadOnlyCollection<TrackDto>>(_http, $"api/playlists/tracks?playlistId={request.PlaylistId}&page={request.Page}&pageSize={request.PageSize}", ct);

    public Task<ServiceResponse<IReadOnlyCollection<int>>> GetTrackIdsForPlaylists(TracksForPlaylistsRequestDto request, CancellationToken ct = default)
        => ApiClient.PostAsync<IReadOnlyCollection<int>>(_http, $"api/playlists/get-tracks-ids-for-playlists", request, ct);

    public Task<ServiceResponse<PlaylistDto>> CreateAsync(PlaylistCreateRequestDto request, CancellationToken ct = default)
        => ApiClient.PostAsync<PlaylistDto>(_http, "api/playlists/create", request, ct);

    public Task<ServiceResponse<PlaylistDto>> UpdateAsync(PlaylistUpdateRequestDto request, CancellationToken ct = default)
        => ApiClient.PutAsync<PlaylistDto>(_http, $"api/playlists/update?id={request.Id}", request, ct);

    public Task<ServiceResponse<bool>> DeleteAsync(int id, CancellationToken ct = default)
        => ApiClient.DeleteAsync<bool>(_http, $"api/playlists/delete?id={id}", null, ct);

    public Task<ServiceResponse<List<PlaylistMemberDto>>> MembersAsync(PlaylistMembersRequestDto req, CancellationToken ct = default)
        => ApiClient.GetAsync<List<PlaylistMemberDto>>(_http, $"api/playlists/members?playlistId={req.PlaylistId}&page={req.Page}&pageSize={req.PageSize}", ct);

    public Task<ServiceResponse<bool>> InviteByEmailAsync(AddPlaylistMemberRequestDto request, CancellationToken ct = default)
        => ApiClient.PostAsync<bool>(_http, "api/playlists/invite-by-email", request, ct);

    public Task<ServiceResponse<List<PlaylistInviteDto>>> GetMyInvitesAsync(MyInvitesRequestDto request, CancellationToken ct = default)
        => ApiClient.GetAsync<List<PlaylistInviteDto>>(_http, $"api/playlists/get-my-invites?page={request.Page}&pageSize={request.PageSize}", ct);

    public Task<ServiceResponse<int>> GetMyInvitesCountAsync(CancellationToken ct = default)
        => ApiClient.GetAsync<int>(_http, $"api/playlists/get-my-invites-count", ct);

    public Task<ServiceResponse<bool>> ReplyInviteAsync(RespondPlaylistInviteRequestDto request, CancellationToken ct = default)
        => ApiClient.PostAsync<bool>(_http, "api/playlists/reply-invite", request, ct);

    public Task<ServiceResponse<bool>> UpdateMemberAsync(UpdatePlaylistMemberRequestDto request, CancellationToken ct = default)
        => ApiClient.PutAsync<bool>(_http, "api/playlists/update-member", request, ct);

    public Task<ServiceResponse<bool>> RemoveMemberAsync(DeletePlaylistMemberRequestDto request, CancellationToken ct = default)
        => ApiClient.DeleteAsync<bool>(_http, "api/playlists/remove-member", request, ct);

    public Task<ServiceResponse<bool>> LeaveAsync(LeavePlaylistRequestDto request, CancellationToken ct = default)
        => ApiClient.DeleteAsync<bool>(_http, "api/playlists/leave", request, ct);
    
    public Task<ServiceResponse<SharePlaylistTokenResponseDto>> CreateShareTokenAsync(int playlistId, CancellationToken ct = default)
        => ApiClient.PostAsync<SharePlaylistTokenResponseDto>(_http, $"api/playlists/create-share-token?playlistId={playlistId}", body: null, ct);

    public Task<ServiceResponse<JoinPlaylistByTokenResponseDto>> JoinByTokenAsync(int playlistId, SharePlaylistRequestDto request, CancellationToken ct = default)
        => ApiClient.PostAsync<JoinPlaylistByTokenResponseDto>(_http, $"api/playlists/join-by-share-token?playlistId={playlistId}", request, ct);
}