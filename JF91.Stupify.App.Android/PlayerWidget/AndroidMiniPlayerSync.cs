using System;
using System.Threading;
using System.Threading.Tasks;
using JF91.Stupify.App.Core.Abstractions.Playback;
using JF91.Stupify.App.Services;

namespace JF91.Stupify.App.Android.PlayerWidget;

public sealed class AndroidMiniPlayerSync : IDisposable
{
    private readonly IPlaybackEngine _engine;
    private readonly IPlaybackQueue _queue;
    private readonly IMiniPlayerNotifier _mini;

    private int _updateInFlight;
    private DateTime _lastPositionUpdateUtc = DateTime.MinValue;

    // You said Step 5 already knows foreground/background.
    // If you already have a lifecycle signal, plug it here.
    private volatile bool _isInBackground;

    public AndroidMiniPlayerSync(IPlaybackEngine engine, IPlaybackQueue queue, IMiniPlayerNotifier mini)
    {
        _engine = engine;
        _queue = queue;
        _mini = mini;

        _engine.TrackChanged += OnSomethingChanged;
        _engine.PlaybackStateChanged += OnSomethingChanged;
        _engine.PositionChanged += OnPositionChanged;

        // Optional (if you want next/prev enabled state or track changes driven by queue)
        _queue.QueueChanged += OnSomethingChanged;
        _queue.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(PlaybackQueue.CurrentIndex))
                OnSomethingChanged(this, EventArgs.Empty);
        };
    }

    // Call from your Android lifecycle glue:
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
        _mini.Hide(); // optional: hide when app is visible
    }

    private void OnSomethingChanged(object? sender, EventArgs e) => TriggerUpdate();

    private void OnPositionChanged(object? sender, int seconds)
    {
        // Throttle position updates (notifications are expensive)
        var now = DateTime.UtcNow;
        if ((now - _lastPositionUpdateUtc).TotalMilliseconds < 900)
            return;

        _lastPositionUpdateUtc = now;
        TriggerUpdate();
    }

    private void TriggerUpdate()
    {
        if (!_isInBackground)
            return;

        // prevent storms (events can spam)
        if (Interlocked.Exchange(ref _updateInFlight, 1) == 1)
            return;

        _ = Task.Run(() =>
        {
            try
            {
                // Your notifier can pull state from engine/queue internally,
                // or you can pass a DTO/state object if you designed it that way.
                _mini.ShowOrUpdate();
            }
            finally
            {
                Interlocked.Exchange(ref _updateInFlight, 0);
            }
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