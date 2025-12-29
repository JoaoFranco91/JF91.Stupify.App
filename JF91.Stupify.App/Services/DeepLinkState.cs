using JF91.Stupify.App.Core.Abstractions.Sharing;
using JF91.Stupify.App.Core.Models;

namespace JF91.Stupify.App.Services;

public sealed class DeepLinkState : IDeepLinkState
{
    private readonly object _gate = new();
    private DeepLinkRequest? _pending;

    public void SetPending(DeepLinkRequest req)
    {
        lock (_gate)
            _pending = req;
    }

    public bool TryTake(out DeepLinkRequest? req)
    {
        lock (_gate)
        {
            req = _pending;
            _pending = null;
            return req is not null;
        }
    }

    public DeepLinkRequest? Peek()
    {
        lock (_gate)
            return _pending;
    }

    public void Clear()
    {
        lock (_gate)
            _pending = null;
    }
}
