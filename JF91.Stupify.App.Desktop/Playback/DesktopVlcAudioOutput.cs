using System;
using System.Threading;
using System.Threading.Tasks;
using JF91.Stupify.App.Core.Abstractions.Playback;
using LibVLCSharp.Shared;

namespace JF91.Stupify.App.Desktop.Playback;

public sealed class DesktopVlcAudioOutput : IAudioOutput
{
    private readonly LibVLC _libVlc;
    private readonly MediaPlayer _player;

    private Media? _media;
    private string? _url;
    private string? _bearer;
    private int _pendingStartSeconds;

    private int _positionSeconds;
    private int _durationSeconds;
    private bool _isPlaying;
    private bool _eventsWired;

    public bool IsPlaying => _isPlaying;
    public int PositionSeconds => _positionSeconds;
    public int DurationSeconds => _durationSeconds; // 0 if unknown

    public event EventHandler? PlaybackEnded;

    public DesktopVlcAudioOutput()
    {
        _libVlc = new LibVLC();
        _player = new MediaPlayer(_libVlc);

        WireEventsOnce();
    }

    public Task LoadAsync(
        string url,
        string? bearerToken,
        int startPositionSeconds = 0,
        CancellationToken ct = default)
    {
        _url = url;
        _bearer = bearerToken;
        _pendingStartSeconds = Math.Max(0, startPositionSeconds);

        // Create/replace media
        DisposeMedia();

        _media = new Media(_libVlc, new Uri(url));

        if (!string.IsNullOrWhiteSpace(bearerToken))
        {
            // JWT header (LibVLC option)
            _media.AddOption($":http-header=Authorization: Bearer {bearerToken}");
        }

        _player.Media = _media;

        // Reset known state (duration may update later)
        _positionSeconds = _pendingStartSeconds;
        _durationSeconds = 0;
        _isPlaying = false;

        return Task.CompletedTask;
    }

    public Task PlayAsync(CancellationToken ct = default)
    {
        if (_player.Media is null)
            throw new InvalidOperationException("No media loaded. Call LoadAsync() before PlayAsync().");

        var ok = _player.Play();
        if (!ok)
            throw new InvalidOperationException("LibVLC failed to start playback.");

        _isPlaying = true;

        // Seek after starting (VLC often needs a small delay)
        if (_pendingStartSeconds > 0)
        {
            var seekTo = _pendingStartSeconds;
            _pendingStartSeconds = 0;

            _ = Task.Run(async () =>
            {
                try
                {
                    await Task.Delay(200, ct);
                    _player.Time = seekTo * 1000L;
                }
                catch { /* ignore */ }
            }, ct);
        }

        return Task.CompletedTask;
    }

    public Task PauseAsync(CancellationToken ct = default)
    {
        // LibVLC has SetPause(true) or Pause()
        _player.SetPause(true);
        _isPlaying = false;
        return Task.CompletedTask;
    }

    public Task SeekAsync(int positionSeconds, CancellationToken ct = default)
    {
        var sec = Math.Max(0, positionSeconds);
        _player.Time = sec * 1000L;
        _positionSeconds = sec;
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken ct = default)
    {
        try
        {
            _player.Stop();
        }
        catch { /* ignore */ }

        _isPlaying = false;
        return Task.CompletedTask;
    }

    private void WireEventsOnce()
    {
        if (_eventsWired) return;
        _eventsWired = true;

        _player.TimeChanged += (_, e) =>
        {
            _positionSeconds = (int)(e.Time / 1000);
        };

        _player.LengthChanged += (_, e) =>
        {
            // e.Length is milliseconds
            var sec = (int)(e.Length / 1000);
            _durationSeconds = Math.Max(0, sec);
        };

        _player.EndReached += (_, __) =>
        {
            _isPlaying = false;
            PlaybackEnded?.Invoke(this, EventArgs.Empty);
        };

        // Optional: consider errors as "ended" (or handle differently)
        _player.EncounteredError += (_, __) =>
        {
            _isPlaying = false;
            PlaybackEnded?.Invoke(this, EventArgs.Empty);
        };
    }

    private void DisposeMedia()
    {
        try { _media?.Dispose(); } catch { }
        _media = null;
    }

    public void Dispose()
    {
        try { _player.Stop(); } catch { }
        DisposeMedia();

        try { _player.Dispose(); } catch { }
        try { _libVlc.Dispose(); } catch { }
    }
}