using JF91.Stupify.App.Core.Enums;

namespace JF91.Stupify.App.Core.Models;

public sealed record DeepLinkRequest(
    DeepLinkTarget Target,
    int? TrackId = null,
    int? PlaylistId = null,
    string? Token = null,
    string? Raw = null
);
