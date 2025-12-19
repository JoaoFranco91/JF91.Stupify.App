using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Android.Content;
using Android.Media;
using Android.Net;
using JF91.Stupify.App.Core.Abstractions.Playback;
using Uri = Android.Net.Uri;

namespace JF91.Stupify.App.Android.Playback;

public sealed class AndroidMediaPlayerAudioOutput : IAudioOutput
{
    private readonly Context _ctx;
    private MediaPlayer? _mp;

    public event EventHandler? PlaybackEnded;

    public bool IsPlaying => _mp?.IsPlaying ?? false;

    public int PositionSeconds
        => _mp is null ? 0 : (int)Math.Max(0, _mp.CurrentPosition / 1000);

    public int DurationSeconds
        => _mp is null || _mp.Duration <= 0 ? 0 : (int)Math.Max(0, _mp.Duration / 1000);

    public AndroidMediaPlayerAudioOutput(Context ctx)
    {
        _ctx = ctx.ApplicationContext;
    }

    public async Task LoadAsync(string url, string? bearerToken, int startPositionSeconds = 0, CancellationToken ct = default)
    {
        await StopAsync(ct);

        _mp = new MediaPlayer();
        _mp.SetAudioStreamType(Stream.Music);

        _mp.Completion += (_, __) => PlaybackEnded?.Invoke(this, EventArgs.Empty);

        var uri = Uri.Parse(url);

        IDictionary<string, string>? headers = null;
        if (!string.IsNullOrWhiteSpace(bearerToken))
        {
            headers = new Dictionary<string, string>
            {
                ["Authorization"] = $"Bearer {bearerToken}"
            };
        }

        // Important: SetDataSource + PrepareAsync
        _mp.SetDataSource(_ctx, uri, headers);
        var tcs = new TaskCompletionSource();

        void OnPrepared(object? s, EventArgs e)
        {
            _mp!.Prepared -= OnPrepared;
            tcs.TrySetResult();
        }

        _mp.Prepared += OnPrepared;
        _mp.PrepareAsync();

        using (ct.Register(() => tcs.TrySetCanceled()))
            await tcs.Task;

        if (startPositionSeconds > 0)
            _mp.SeekTo(startPositionSeconds * 1000);
    }

    public Task PlayAsync(CancellationToken ct = default)
    {
        _mp?.Start();
        return Task.CompletedTask;
    }

    public Task PauseAsync(CancellationToken ct = default)
    {
        if (_mp?.IsPlaying == true)
            _mp.Pause();
        return Task.CompletedTask;
    }

    public Task SeekAsync(int positionSeconds, CancellationToken ct = default)
    {
        if (_mp is null) return Task.CompletedTask;
        _mp.SeekTo(Math.Max(0, positionSeconds) * 1000);
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken ct = default)
    {
        try
        {
            if (_mp != null)
            {
                _mp.Stop();
                _mp.Reset();
                _mp.Release();
                _mp.Dispose();
            }
        }
        catch { /* ignore */ }
        finally
        {
            _mp = null;
        }

        return Task.CompletedTask;
    }

    public void Dispose()
    {
        try { _ = StopAsync(); } catch { }
    }
}