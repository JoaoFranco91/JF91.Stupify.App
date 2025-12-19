using System;
using System.ComponentModel;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Threading;
using JF91.Stupify.App.Core.Abstractions.Navigation;
using JF91.Stupify.App.Core.Abstractions.Platform;
using JF91.Stupify.App.Core.Abstractions.Playback;
using JF91.Stupify.App.Core.DTOs.Playback;
using JF91.Stupify.App.Core.DTOs.Track;
using JF91.Stupify.App.Core.Models;
using JF91.Stupify.App.ViewModels;

namespace JF91.Stupify.App.Services;

public sealed class PlaybackReporter : IDisposable
{
    private readonly IPlaybackApi _api;
    private readonly IDeviceInfo _device;
    private readonly IPlaybackEngine _player;
    private readonly AuthSession _session;
    private readonly INavigationService _nav;

    // Battery-friendly: 10–15s feels good; you had 12s which is perfect.
    private readonly TimeSpan _interval = TimeSpan.FromSeconds(12);

    private CancellationTokenSource? _cts;
    private Task? _loop;

    private TrackDto? _lastTrack;
    private bool _lastIsPlaying;
    private int? _lastTrackId;
    private int _lastReportedPosition;
    private DateTimeOffset _lastSentAt = DateTimeOffset.MinValue;

    public PlaybackReporter(
        IPlaybackApi api,
        IDeviceInfo device,
        IPlaybackEngine player,
        AuthSession session,
        INavigationService nav)
    {
        _api = api;
        _device = device;
        _player = player;
        _session = session;
        _nav = nav;
    }

    /// <summary>
    /// Call once at startup (Boot integration). Keeps the reporter attached to player state.
    /// It will only actively send while a track is playing.
    /// </summary>
    public void Start()
    {
        if (_cts != null) return;

        // Listen for player state changes so we can flush immediately on important transitions
        if (_player is INotifyPropertyChanged npc)
            npc.PropertyChanged += OnPlayerPropertyChanged;

        _cts = new CancellationTokenSource();
        _loop = Task.Run(() => LoopAsync(_cts.Token));
    }

    public void Stop()
    {
        // Unsubscribe
        if (_player is INotifyPropertyChanged npc)
            npc.PropertyChanged -= OnPlayerPropertyChanged;

        _cts?.Cancel();
        _cts = null;
    }

    public async Task FlushAsync(CancellationToken ct = default)
    {
        var current = _player.Current;
        if (current is null)
            return;

        await _api.ProgressAsync(new PlaybackProgressRequestDto
        {
            TrackId = current.Id,
            PositionSeconds = _player.PositionSeconds,
            IsPlaying = _player.IsPlaying,
            DeviceId = _device.DeviceId
        }, ct);

        _lastTrackId = current.Id;
        _lastReportedPosition = _player.PositionSeconds;
        _lastIsPlaying = _player.IsPlaying;
    }


    private void OnPlayerPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        // We care about these transitions:
        // - Track change -> send immediately (playing or not)
        // - IsPlaying false -> flush immediately (stop/pause)
        // - IsPlaying true -> send immediately (start playing)
        if (e.PropertyName is not (nameof(IPlaybackEngine.Current) or nameof(IPlaybackEngine.IsPlaying)))
            return;

        var current = _player.Current;
        var isPlaying = _player.IsPlaying;

        var trackChanged = (current?.Id != _lastTrack?.Id);
        var playStateChanged = (isPlaying != _lastIsPlaying);

        _lastTrack = current;
        _lastIsPlaying = isPlaying;

        if (trackChanged || playStateChanged)
        {
            // fire-and-forget; reporter must not block UI
            _ = SendProgressAsync(force: true, CancellationToken.None);
        }
    }

    private async Task LoopAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try
            {
                if (HasMeaningfulChange())
                    await FlushAsync(ct);
            }
            catch { /* never crash */ }

            try { await Task.Delay(_interval, ct); } catch { }
        }
    }

    private async Task SendProgressAsync(bool force, CancellationToken ct)
    {
        var current = _player.Current;
        if (current is null) return;

        var pos = _player.PositionSeconds;
        var isPlaying = _player.IsPlaying;

        // Throttle: don’t send if position didn’t change much and not forced
        // (helps if PositionSeconds isn’t being updated yet / or is noisy)
        var now = DateTimeOffset.UtcNow;
        var secondsSinceLast = (now - _lastSentAt).TotalSeconds;

        if (!force)
        {
            // If nothing changed, skip
            if (pos == _lastReportedPosition) return;

            // Hard safety: don’t send faster than ~6s even if position updates rapidly
            if (secondsSinceLast < 6) return;
        }

        _lastReportedPosition = pos;
        _lastSentAt = now;

        ServiceResponse<bool> resp;
        try
        {
            resp = await _api.ProgressAsync(new PlaybackProgressRequestDto
            {
                TrackId = current.Id,
                PositionSeconds = pos,
                IsPlaying = isPlaying,
                DeviceId = _device.DeviceId
            }, ct);
        }
        catch
        {
            return;
        }

        // If token expired / revoked -> force logout and navigate to Login
        if (!resp.Success && resp.StatusCode == System.Net.HttpStatusCode.Unauthorized)
        {
            // Prevent loops (best effort)
            await HandleUnauthorizedAsync();
        }
    }

    private async Task HandleUnauthorizedAsync()
    {
        try
        {
            await _session.LogoutAsync();

            // UI navigation must happen on UI thread
            Dispatcher.UIThread.Post(() =>
            {
                _nav.NavigateTo<LoginViewModel>();
            });
        }
        catch
        {
            // swallow
        }
    }
    
    private bool HasMeaningfulChange()
    {
        var c = _player.Current;
        if (c is null) return false;

        if (_lastTrackId != c.Id) return true;
        if (_lastIsPlaying != _player.IsPlaying) return true;

        // Only report if position moved enough (ex: 5 seconds)
        if (Math.Abs(_player.PositionSeconds - _lastReportedPosition) >= 5) return true;

        return false;
    }

    public void Dispose() => Stop();
}