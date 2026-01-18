using System;
using System.Threading;
using System.Threading.Tasks;
using AVFoundation;
using CoreFoundation;
using CoreMedia;
using Foundation;
using JF91.Stupify.App.Core.Abstractions.Playback;
using UIKit;

namespace JF91.Stupify.App.iOS.Playback;

public sealed class IosAvPlayerAudioOutput : IAudioOutput
{
    private AVPlayer? _player;
    private NSObject? _endObserver;

    // ✅ periodic time observer token
    private NSObject? _timeObserver;

    // ✅ stable cached position (seconds)
    private int _posCache;

    public event EventHandler? PlaybackEnded;

    public bool IsPlaying => _player?.Rate > 0;

    // ✅ Never read AVPlayer.CurrentTime here (it’s what causes 0/NaN glitches)
    public int PositionSeconds => Volatile.Read(ref _posCache);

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

    public async Task LoadAsync(
        string url,
        string? bearerToken,
        int startPositionSeconds = 0,
        CancellationToken ct = default)
    {
        // ✅ avoid races
        await StopAsync(ct);

        Volatile.Write(ref _posCache, 0);

        var nsUrl = NSUrl.FromString(url)!;

        NSDictionary? options = null;
        if (!string.IsNullOrWhiteSpace(bearerToken))
        {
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
        var player = new AVPlayer(item);
        _player = player;

        // Playback end notification
        _endObserver?.Dispose();
        _endObserver = NSNotificationCenter.DefaultCenter.AddObserver(
            AVPlayerItem.DidPlayToEndTimeNotification,
            _ => PlaybackEnded?.Invoke(this, EventArgs.Empty),
            item
        );

        // ✅ The definitive fix:
        // Keep a stable position cache updated from the MAIN THREAD.
        AttachTimeObserver(player);

        // ✅ initial seek (also updates cache optimistically)
        if (startPositionSeconds > 0)
            await SeekAsync(startPositionSeconds, ct);
    }

    public Task PlayAsync(CancellationToken ct = default)
    {
        _player?.Play();
        return Task.CompletedTask;
    }

    public Task PauseAsync(CancellationToken ct = default)
    {
        _player?.Pause();
        // no need to touch cache: time observer already captured last time
        return Task.CompletedTask;
    }

    public async Task SeekAsync(int positionSeconds, CancellationToken ct = default)
    {
        var p = _player;
        if (p is null) return;

        positionSeconds = Math.Max(0, positionSeconds);

        // ✅ optimistic cache update so engine/notifier never sees 0
        Volatile.Write(ref _posCache, positionSeconds);

        var tcs = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var time = CMTime.FromSeconds(positionSeconds, preferredTimeScale: 1000);

        UIApplication.SharedApplication.BeginInvokeOnMainThread(() =>
        {
            try
            {
                p.Seek(time, finished =>
                {
                    try { tcs.TrySetResult(finished); }
                    catch { tcs.TrySetResult(false); }
                });
            }
            catch
            {
                tcs.TrySetResult(false);
            }
        });

        using (ct.Register(() => tcs.TrySetCanceled(ct)))
        {
            try { await tcs.Task; } catch { /* ignore */ }
        }

        // ✅ after seek completion, the periodic observer will keep cache correct
        // (no read-back from CurrentTime here, to avoid transient 0)
    }

    public Task StopAsync(CancellationToken ct = default)
    {
        try
        {
            var p = _player;

            if (p != null)
            {
                // ✅ detach time observer safely on main thread
                DetachTimeObserver(p);

                p.Pause();
                p.ReplaceCurrentItemWithPlayerItem(null);
                p.Dispose();
            }
        }
        catch { }
        finally
        {
            _player = null;
            Volatile.Write(ref _posCache, 0);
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

    private void AttachTimeObserver(AVPlayer player)
    {
        // make sure any previous observer is gone
        DetachTimeObserver(player);

        // Update cache ~2x/second (cheap + stable)
        var interval = CMTime.FromSeconds(0.5, preferredTimeScale: 1000);

        _timeObserver = player.AddPeriodicTimeObserver(interval, DispatchQueue.MainQueue, t =>
        {
            var sec = t.Seconds;
            if (double.IsNaN(sec) || double.IsInfinity(sec) || sec < 0)
                return;

            Volatile.Write(ref _posCache, (int)sec);
        });
    }

    private void DetachTimeObserver(AVPlayer player)
    {
        try
        {
            if (_timeObserver != null)
            {
                player.RemoveTimeObserver(_timeObserver);
                _timeObserver.Dispose();
                _timeObserver = null;
            }
        }
        catch
        {
            // ignore
            _timeObserver = null;
        }
    }
}