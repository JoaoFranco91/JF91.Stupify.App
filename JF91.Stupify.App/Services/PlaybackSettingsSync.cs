using System;
using System.ComponentModel;
using System.Threading;
using System.Threading.Tasks;
using JF91.Stupify.App.Core.Abstractions.Playback;
using JF91.Stupify.App.Core.DTOs.Playback;

namespace JF91.Stupify.App.Services;

public sealed class PlaybackSettingsSync : IDisposable
{
    private readonly IPlaybackQueue _queue;
    private readonly IPlaybackSettingsStore _store;

    private int _suppress;
    private int _saveInFlight;

    public PlaybackSettingsSync(IPlaybackQueue queue, IPlaybackSettingsStore store)
    {
        _queue = queue;
        _store = store;

        if (_queue is INotifyPropertyChanged npc)
            npc.PropertyChanged += OnQueuePropertyChanged;
    }

    public async Task InitializeAsync(CancellationToken ct = default)
    {
        // Load persisted settings and apply to queue once
        var s = await _store.GetAsync(ct);

        try
        {
            _suppress++;
            _queue.RepeatMode = s.RepeatMode;

            _queue.SetShuffleEnabled(s.ShuffleEnabled);
        }
        finally
        {
            _suppress--;
        }
    }

    private void OnQueuePropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (_suppress > 0) return;

        if (e.PropertyName != nameof(IPlaybackQueue.ShuffleEnabled) &&
            e.PropertyName != nameof(IPlaybackQueue.RepeatMode))
            return;

        // Fire-and-forget but avoid overlapping saves
        _ = SaveLatestAsync();
    }

    private async Task SaveLatestAsync()
    {
        // Coalesce: if a save is already running, just skip; next change will trigger again.
        if (Interlocked.Exchange(ref _saveInFlight, 1) == 1)
            return;

        try
        {
            var dto = new PlaybackSettingsDto
            {
                ShuffleEnabled = _queue.ShuffleEnabled,
                RepeatMode = _queue.RepeatMode
            };

            await _store.SaveAsync(dto);
        }
        catch
        {
            // swallow: settings persistence should never crash app
        }
        finally
        {
            Interlocked.Exchange(ref _saveInFlight, 0);
        }
    }

    public void Dispose()
    {
        if (_queue is INotifyPropertyChanged npc)
            npc.PropertyChanged -= OnQueuePropertyChanged;
    }
}