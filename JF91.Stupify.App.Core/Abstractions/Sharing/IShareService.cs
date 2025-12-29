namespace JF91.Stupify.App.Core.Abstractions.Sharing;

public interface IShareService
{
    Task ShareTextAsync(string text, string? title = null, CancellationToken ct = default);
    Task CopyToClipboardAsync(string text, CancellationToken ct = default);
}
