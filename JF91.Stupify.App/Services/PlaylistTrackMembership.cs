using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Threading;
using JF91.Stupify.App.Core.Abstractions.Playlist;
using JF91.Stupify.App.Core.DTOs.Playlist;

namespace JF91.Stupify.App.Services;

public sealed class PlaylistTrackMembership : IPlaylistTrackMembership
{
    private readonly IPlaylistsApi _api;
    private HashSet<int> _trackIds = new();

    public event EventHandler? Changed;

    public PlaylistTrackMembership(IPlaylistsApi api)
    {
        _api = api;
    }

    public bool ContainsTrack(int trackId) => _trackIds.Contains(trackId);

    public async Task RefreshAsync(IEnumerable<int> playlistIds, CancellationToken ct = default)
    {
        var ids = playlistIds?.Distinct().ToArray() ?? Array.Empty<int>();
        if (ids.Length == 0)
        {
            _trackIds = new HashSet<int>();
            RaiseChanged();
            return;
        }

        var request = new TracksForPlaylistsRequestDto { PlaylistIds = ids };

        var resp = await _api.GetTrackIdsForPlaylists(request, ct);
        if (!resp.Success || resp.Data is null)
            return;

        _trackIds = resp.Data is HashSet<int> hs
            ? hs
            : new HashSet<int>(resp.Data);

        RaiseChanged();
    }
    
    public void MarkTrackAdded(int trackId)
    {
        if (trackId <= 0) return;

        // If it’s newly added, notify UI
        if (_trackIds.Add(trackId))
            RaiseChanged();
    }
    
    private void RaiseChanged()
    {
        // Always notify on UI thread
        Dispatcher.UIThread.Post(() => Changed?.Invoke(this, EventArgs.Empty));
    }
}
