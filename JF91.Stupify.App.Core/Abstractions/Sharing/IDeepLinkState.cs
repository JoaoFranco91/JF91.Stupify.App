using JF91.Stupify.App.Core.Models;

namespace JF91.Stupify.App.Core.Abstractions.Sharing;

public interface IDeepLinkState
{
    void SetPending(DeepLinkRequest req);
    bool TryTake(out DeepLinkRequest? req);
    DeepLinkRequest? Peek();
    void Clear();
}
