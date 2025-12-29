using System.Threading;
using System.Threading.Tasks;
using JF91.Stupify.App.Core.Abstractions.Sharing;
using JF91.Stupify.App.Infrastructure.Sharing;

namespace JF91.Stupify.App.Services;

public sealed class DeepLinkInbox : IDeepLinkInbox
{
    private readonly IDeepLinkRouter _router;

    public DeepLinkInbox(IDeepLinkRouter router)
    {
        _router = router;
    }

    public async Task ReceiveAsync(string raw, CancellationToken ct = default)
    {
        if (!DeepLinkParser.TryParse(raw, out var req))
            return;

        await _router.RouteAsync(req, ct);
    }
}

