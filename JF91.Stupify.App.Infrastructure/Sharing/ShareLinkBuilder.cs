namespace JF91.Stupify.App.Infrastructure.Sharing;

public static class ShareLinkBuilder
{
    private const string Scheme = "stupify";

    // ✅ domain that WhatsApp will recognize as a link
    private const string WebBase = "https://stupifyapp.com";

    // Internal deep links (keep if you want)
    public static string TrackScheme(int trackId)
        => $"{Scheme}://track/{trackId}";

    public static string PlaylistScheme(int playlistId, string? joinToken = null)
        => string.IsNullOrWhiteSpace(joinToken)
            ? $"{Scheme}://playlist?id={playlistId}"
            : $"{Scheme}://playlist?id={playlistId}&jt={Uri.EscapeDataString(joinToken)}";

    // ✅ share these (tapable in WhatsApp)
    public static string Track(int trackId)
        => $"{WebBase}/track/{trackId}";

    public static string Playlist(int playlistId, string? joinToken = null)
        => string.IsNullOrWhiteSpace(joinToken)
            ? $"{WebBase}/playlist/{playlistId}"
            : $"{WebBase}/playlist/{playlistId}?jt={Uri.EscapeDataString(joinToken)}";

    // Optional: a full message that always includes a clickable link + fallback
    public static string TrackMessage(int trackId, string? title = null)
        => string.IsNullOrWhiteSpace(title)
            ? $"{Track(trackId)}\n\nIf it doesn’t open, copy:\n{TrackScheme(trackId)}"
            : $"{title}\n{Track(trackId)}\n\nIf it doesn’t open, copy:\n{TrackScheme(trackId)}";

    public static string PlaylistMessage(int playlistId, string? joinToken, string? title = null)
        => string.IsNullOrWhiteSpace(title)
            ? $"{Playlist(playlistId, joinToken)}\n\nIf it doesn’t open, copy:\n{PlaylistScheme(playlistId, joinToken)}"
            : $"{title}\n{Playlist(playlistId, joinToken)}\n\nIf it doesn’t open, copy:\n{PlaylistScheme(playlistId, joinToken)}";
}


