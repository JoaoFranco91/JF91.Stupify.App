using JF91.Stupify.App.Core.Abstractions.Streaming;
using JF91.Stupify.App.Infrastructure.Models;

namespace JF91.Stupify.App.Infrastructure.Streaming;

public sealed class StreamUrlBuilder : IStreamUrlBuilder
{
    private readonly ApiOptions _opt;

    public StreamUrlBuilder(ApiOptions opt)
    {
        _opt = opt;
    }

    public string Track(int trackId)
    {
        // Your backend: GET api/stream/track?id=123
        // ApiOptions.BaseUrl example: http://192.168.1.91:5141
        var baseUrl = _opt.BaseUrl.TrimEnd('/');
        return $"{baseUrl}/api/stream/track?id={trackId}";
    }
}