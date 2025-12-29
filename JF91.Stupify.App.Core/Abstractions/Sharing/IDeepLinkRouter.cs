using JF91.Stupify.App.Core.Models;

namespace JF91.Stupify.App.Core.Abstractions.Sharing;

public interface IDeepLinkRouter
{
    Task RouteAsync(DeepLinkRequest req, CancellationToken ct = default);
    
    // ✅ NEW: called by Shell.Start() and also immediately after receiving a link
    Task TryProcessPendingAsync(CancellationToken ct = default);
}
