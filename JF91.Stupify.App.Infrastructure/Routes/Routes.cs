namespace JF91.Stupify.App.Infrastructure.Routes;

public class Routes
{
    private const string Api = "api/";

    public const string Me = Api + "me";
    public const string Login = Api + "login";

    public const string LibraryScan = Api + "library/scan";
    public const string LibraryCleanup = Api + "library/cleanup";

    public const string TracksGetById = Api + "tracks/get-by-id";
    public const string TracksList = Api + "tracks/list";

    public const string PlaybackProgress = Api + "playback/progress";
    public const string PlaybackResume = Api + "playback/resume";
    public const string PlaybackRecent = Api + "playback/recent";

    public const string StreamTrack = Api + "stream/track";
}