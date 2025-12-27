using System;
using System.Collections.Generic;
using System.Linq;
using JF91.Stupify.App.Core.Abstractions.Playlist;

namespace JF91.Stupify.App.Services;

public sealed class MyPlaylistsState : IMyPlaylistsState
{
    public IReadOnlyList<int> PlaylistIds { get; private set; } = Array.Empty<int>();
    public void Set(IEnumerable<int> ids) => PlaylistIds = ids.Distinct().ToList();
}