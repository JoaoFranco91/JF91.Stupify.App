using System;
using System.Threading;
using System.Threading.Tasks;
using JF91.Stupify.App.Core.Abstractions.Navigation;
using JF91.Stupify.App.Core.Abstractions.Sharing;
using JF91.Stupify.App.Core.Enums;
using JF91.Stupify.App.Core.Models;
using JF91.Stupify.App.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace JF91.Stupify.App.Services;

public sealed class DeepLinkRouter : IDeepLinkRouter
{
    private readonly IServiceProvider _sp;
    private readonly INavigationService _nav;
    private readonly AuthSession _session;
    private readonly IDeepLinkState _state;

    // Prevent concurrent processing
    private readonly SemaphoreSlim _lock = new(1, 1);

    public DeepLinkRouter(
        IServiceProvider sp,
        INavigationService nav,
        AuthSession session,
        IDeepLinkState state)
    {
        _sp = sp;
        _nav = nav;
        _session = session;
        _state = state;
    }

    public async Task RouteAsync(DeepLinkRequest req, CancellationToken ct = default)
    {
        // Always store last received link (latest wins)
        _state.SetPending(req);

        // Try to execute right now (if app is already running + authenticated)
        await TryProcessPendingAsync(ct);
    }

    public async Task TryProcessPendingAsync(CancellationToken ct = default)
    {
        await _lock.WaitAsync(ct);
        try
        {
            var pending = _state.Peek();
            if (pending is null)
                return;

            // ✅ Auth gate
            // Adjust this line if your AuthSession uses a different way to tell "logged in"
            var isAuthenticated = _session.CurrentUser is not null;

            if (!isAuthenticated)
            {
                // Don’t destroy the normal startup/auth flow.
                // Keep pending; when user logs in and shell starts, it will be processed.
                return;
            }

            // ✅ Ensure Shell is the current root (your desired architecture)
            if (_nav.CurrentViewModel is not ShellViewModel)
            {
                _nav.NavigateTo<ShellViewModel>();

                // If shell is current, start it (safe/idempotent)
                if (_nav.CurrentViewModel is ShellViewModel s)
                    s.Start();
            }

            if (_nav.CurrentViewModel is not ShellViewModel shell)
                return;

            // Always start (safe)
            shell.Start();

            // ✅ Use the new strategy: Shell owns detail navigation
            if (!_state.TryTake(out var req) || req is null)
                return;

            switch (req.Target)
            {
                case DeepLinkTarget.Track when req.TrackId is > 0:
                    await shell.OpenTrackDetailsAsync(req.TrackId.Value, ct);
                    break;

                case DeepLinkTarget.Playlist when req.PlaylistId is > 0:
                    await shell.OpenPlaylistDetailsAsync(req.PlaylistId.Value, req.Token, ct);
                    break;

                default:
                    // Unknown/invalid -> drop it
                    break;
            }
        }
        finally
        {
            _lock.Release();
        }
    }
}
