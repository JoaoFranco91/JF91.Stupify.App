namespace JF91.Stupify.App.Core.Models;

public sealed record TrackSummary(
    string Id,
    string Title,
    string? Artist,
    TimeSpan? Duration
);

public sealed record TrackDetails(
    string Id,
    string Title,
    string? Artist,
    string? Album,
    TimeSpan? Duration
);