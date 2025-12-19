namespace JF91.Stupify.App.Core.Models;

public sealed record PlaybackProgress(
    string TrackId,
    TimeSpan Position,
    TimeSpan? Duration,
    bool IsPlaying,
    DateTimeOffset ClientTimeUtc
);

public sealed record ResumeInfo(
    string TrackId,
    TimeSpan Position,
    DateTimeOffset UpdatedAtUtc
);

public sealed record RecentItem(
    string TrackId,
    string Title,
    string? Artist,
    TimeSpan Position,
    DateTimeOffset UpdatedAtUtc
);