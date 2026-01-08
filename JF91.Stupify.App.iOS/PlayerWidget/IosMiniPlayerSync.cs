using System;
using System.Threading;
using System.Threading.Tasks;
using JF91.Stupify.App.Core.Abstractions.Playback;
using JF91.Stupify.App.Services;

namespace JF91.Stupify.App.iOS.PlayerWidget;

public sealed class IosMiniPlayerSync : IDisposable
{
    private readonly IPlaybackEngine _engine;
    private readonly IPlaybackQueue _queue;
    private readonly IMiniPlayerNotifier _mini;

    private volatile bool _isInBackground;
    private int _updateInFlight;
    private DateTime _lastPosUtc = DateTime.MinValue;

    public IosMiniPlayerSync(IPlaybackEngine engine, IPlaybackQueue queue, IMiniPlayerNotifier mini)
    {
        _engine = engine;
        _queue = queue;
        _mini = mini;

        _engine.TrackChanged += OnSomethingChanged;
        _engine.PlaybackStateChanged += OnSomethingChanged;
        _engine.PositionChanged += OnPositionChanged;

        _queue.QueueChanged += OnSomethingChanged;
        _queue.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(PlaybackQueue.CurrentIndex))
                OnSomethingChanged(this, EventArgs.Empty);
        };
    }

    public void OnBackgrounded()
    {
        _isInBackground = true;

        if (_engine.Current != null)
            _mini.ShowOrUpdate();
        else
            _mini.Hide();
    }

    public void OnForegrounded()
    {
        _isInBackground = false;

        // optional: hide when visible
        _mini.Hide();
    }

    private void OnSomethingChanged(object? sender, EventArgs e) => TriggerUpdate();

    private void OnPositionChanged(object? sender, int seconds)
    {
        var now = DateTime.UtcNow;
        if ((now - _lastPosUtc).TotalMilliseconds < 900) return;
        _lastPosUtc = now;
        TriggerUpdate();
    }

    private void TriggerUpdate()
    {
        if (!_isInBackground) return;
        if (Interlocked.Exchange(ref _updateInFlight, 1) == 1) return;

        _ = Task.Run(() =>
        {
            try { _mini.ShowOrUpdate(); }
            finally { Interlocked.Exchange(ref _updateInFlight, 0); }
        });
    }

    public void Dispose()
    {
        _engine.TrackChanged -= OnSomethingChanged;
        _engine.PlaybackStateChanged -= OnSomethingChanged;
        _engine.PositionChanged -= OnPositionChanged;
        _queue.QueueChanged -= OnSomethingChanged;
    }
}