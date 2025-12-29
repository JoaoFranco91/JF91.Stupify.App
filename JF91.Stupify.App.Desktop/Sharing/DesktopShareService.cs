using System;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input.Platform;
using JF91.Stupify.App.Core.Abstractions.Sharing;

namespace JF91.Stupify.App.Desktop.Sharing;

public sealed class DesktopShareService : IShareService
{
    private readonly Func<TopLevel?> _getTopLevel;

    public DesktopShareService(Func<TopLevel?> getTopLevel)
    {
        _getTopLevel = getTopLevel;
    }

    public async Task ShareTextAsync(string text, string? title = null, CancellationToken ct = default)
        => await CopyToClipboardAsync(text, ct);

    public async Task CopyToClipboardAsync(string text, CancellationToken ct = default)
    {
        var tl = _getTopLevel();
        var cb = tl?.Clipboard;
        if (cb is null) return;

        await cb.SetTextAsync(text);
        // later: toast/snackbar
    }
}
