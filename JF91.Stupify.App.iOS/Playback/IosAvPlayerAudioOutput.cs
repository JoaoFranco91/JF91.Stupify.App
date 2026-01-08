using System;
using System.Threading;
using System.Threading.Tasks;
using AVFoundation;
using CoreMedia;
using Foundation;
using JF91.Stupify.App.Core.Abstractions.Playback;

namespace JF91.Stupify.App.iOS.Playback;

public sealed class IosAvPlayerAudioOutput : IAudioOutput
{
    private AVPlayer? _player;
    private NSObject? _endObserver;

    public event EventHandler? PlaybackEnded;

    public bool IsPlaying
        => _player?.Rate > 0;

    public int PositionSeconds
        => _player is null ? 0 : (int)Math.Max(0, _player.CurrentTime.Seconds);

    public int DurationSeconds
    {
        get
        {
            var item = _player?.CurrentItem;
            if (item is null) return 0;
            var sec = item.Duration.Seconds;
            if (double.IsNaN(sec) || sec <= 0) return 0;
            return (int)sec;
        }
    }

    public Task LoadAsync(string url, string? bearerToken, int startPositionSeconds = 0, CancellationToken ct = default)
    {
        _ = StopAsync(ct);

        var nsUrl = NSUrl.FromString(url)!;

        NSDictionary? options = null;
        if (!string.IsNullOrWhiteSpace(bearerToken))
        {
            // iOS: inject HTTP headers through AVUrlAsset options
            var headers = new NSDictionary<NSString, NSString>(
                new NSString("Authorization"),
                new NSString($"Bearer {bearerToken}")
            );

            var httpHeaderFieldsKey = new NSString("AVURLAssetHTTPHeaderFieldsKey");

            options = new NSDictionary(httpHeaderFieldsKey, headers);
        }

        var asset = options is null 
            ? new AVUrlAsset(nsUrl, new NSDictionary()) 
            : new AVUrlAsset(nsUrl, options);
        var item = new AVPlayerItem(asset);

        _player = new AVPlayer(item);

        // Playback end notification
        _endObserver?.Dispose();
        _endObserver = NSNotificationCenter.DefaultCenter.AddObserver(
            AVPlayerItem.DidPlayToEndTimeNotification,
            _ => PlaybackEnded?.Invoke(this, EventArgs.Empty),
            item
        );

        if (startPositionSeconds > 0)
        {
            var time = CMTime.FromSeconds(startPositionSeconds, 1);
            _player.Seek(time);
        }

        return Task.CompletedTask;
    }

    public Task PlayAsync(CancellationToken ct = default)
    {
        _player?.Play();
        return Task.CompletedTask;
    }

    public Task PauseAsync(CancellationToken ct = default)
    {
        _player?.Pause();
        return Task.CompletedTask;
    }

    public Task SeekAsync(int positionSeconds, CancellationToken ct = default)
    {
        if (_player is null) return Task.CompletedTask;
        var time = CMTime.FromSeconds(Math.Max(0, positionSeconds), 1);
        _player.Seek(time);
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken ct = default)
    {
        try
        {
            _player?.Pause();
            _player?.ReplaceCurrentItemWithPlayerItem(null);
            _player?.Dispose();
        }
        catch { }
        finally
        {
            _player = null;
        }

        try
        {
            _endObserver?.Dispose();
            _endObserver = null;
        }
        catch { }

        return Task.CompletedTask;
    }

    public void Dispose()
    {
        try { _ = StopAsync(); } catch { }
    }
}