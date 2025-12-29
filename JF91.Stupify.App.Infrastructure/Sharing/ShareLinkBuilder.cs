namespace JF91.Stupify.App.Infrastructure.Sharing;

public static class ShareLinkBuilder
{
    private const string Scheme = "stupify";

    // public static string Track(int trackId)
    //     => $"{Scheme}://track?id={trackId}";
    
    public static string Track(int trackId)
        => $"{Scheme}://track/{trackId}";

    // ✅ MVP2: add optional join token
    public static string Playlist(int playlistId, string? joinToken = null)
        => string.IsNullOrWhiteSpace(joinToken)
            ? $"{Scheme}://playlist?id={playlistId}"
            : $"{Scheme}://playlist?id={playlistId}&jt={Uri.EscapeDataString(joinToken)}";
}

