namespace JF91.Stupify.App.Core.Abstractions.Sharing;

public interface IDeepLinkInbox
{
    Task ReceiveAsync(string raw, CancellationToken ct = default);
}
