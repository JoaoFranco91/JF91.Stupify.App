using Foundation;

namespace JF91.Stupify.App.iOS.PlayerWidget;

internal static class NowPlayingKeys
{
    // MPMediaItemProperty*
    public static readonly NSString Title            = new("title");
    public static readonly NSString Artist           = new("artist");
    public static readonly NSString PlaybackDuration = new("playbackDuration");
    public static readonly NSString Artwork          = new("artwork");

    // MPNowPlayingInfoProperty*
    public static readonly NSString ElapsedPlaybackTime = new("MPNowPlayingInfoPropertyElapsedPlaybackTime");
    public static readonly NSString PlaybackRate        = new("MPNowPlayingInfoPropertyDefaultPlaybackRate");

    // ✅ Important: tells iOS what "normal speed" is (prevents 0:00 resets on pause/seek)
    public static readonly NSString DefaultPlaybackRate = new("MPNowPlayingInfoPropertyDefaultPlaybackRate");

    // MPNowPlayingInfoCenter property name (ObjC)
    public static readonly NSString NowPlayingInfoKey = new("nowPlayingInfo");

    // ✅ MPNowPlayingInfoCenter.playbackState (KVC key)
    public static readonly NSString PlaybackStateKey = new("playbackState");
}
