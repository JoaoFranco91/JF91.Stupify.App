using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using JF91.Stupify.App.Core.Abstractions.Playback;
using JF91.Stupify.App.Core.DTOs.Track;
using JF91.Stupify.App.Core.Enums;
using JF91.Stupify.App.Core.Models;

namespace JF91.Stupify.App.Services;

public sealed partial class PlaybackQueue : ObservableObject, IPlaybackQueue
{
    private readonly IPlaybackEngine _engine;
    private readonly IPlaybackSettings _settings;
    private readonly Random _rng = new();

    public event EventHandler? QueueChanged;
    private readonly ObservableCollection<QueueItem> _items = new();
    private List<int>? _shuffledOrder; // stores indices into _items
    private int _autoAdvanceInFlight;

    [ObservableProperty] private int _currentIndex = -1;
    [ObservableProperty] private bool _shuffleEnabled;
    [ObservableProperty] private RepeatMode _repeatMode = RepeatMode.Off;

    public PlaybackQueue(IPlaybackEngine engine, IPlaybackSettings settings)
    {
        _engine = engine;
        _settings = settings;

        // When queue changes, notify listeners (Library/Playlists rows, etc)
        _items.CollectionChanged += (_, __) => QueueChanged?.Invoke(this, EventArgs.Empty);

        // If engine fails mid-track, queue state remains; UI can show retry.
        // Optionally: auto-advance on PlaybackEnded (if you already expose it).
        _engine.TrackChanged += (_, __) =>
        {
            OnPropertyChanged(nameof(CurrentTrack));
        };
        
        // ✅ AUTO-ADVANCE when a track ends
        _engine.PlaybackEnded += (_, __) =>
        {
            // If user requested "End of track", consume it here and DO NOT auto-advance.
            if (_settings.SleepTimer == SleepTimerOption.EndOfTrack)
            {
                _settings.SleepTimer = SleepTimerOption.Off;
                return;
            }

            _ = AutoAdvanceAsync();
        };
    }

    public IReadOnlyList<QueueItem> Items => _items;

    public TrackDto? CurrentTrack
        => (_currentIndex >= 0 && _currentIndex < _items.Count)
            ? _items[_currentIndex].Track
            : null;

    public async Task PlaySingleAsync(TrackDto track, CancellationToken ct = default)
        => await PlayQueueAsync(new[] { track }, startIndex: 0, ct);

    public async Task PlayQueueAsync(IReadOnlyList<TrackDto> tracks, int startIndex, CancellationToken ct = default)
    {
        _items.Clear();
        foreach (var t in tracks)
            _items.Add(new QueueItem(t));

        _shuffledOrder = null;
        RebuildShuffleIfNeeded();

        if (_items.Count == 0)
        {
            CurrentIndex = -1;
            OnPropertyChanged(nameof(CurrentTrack));
            return;
        }

        startIndex = Math.Clamp(startIndex, 0, _items.Count - 1);
        CurrentIndex = startIndex;
        OnPropertyChanged(nameof(CurrentTrack));

        // Use engine as the actual player
        await _engine.PlayAsync(_items[startIndex].Track, ct);
    }

    public void Clear()
    {
        _items.Clear();
        _shuffledOrder = null;
        CurrentIndex = -1;
        OnPropertyChanged(nameof(CurrentTrack));
    }

    public void EnqueueNext(TrackDto track)
    {
        if (_items.Count == 0 || CurrentIndex < 0)
        {
            _items.Add(new QueueItem(track));
            if (CurrentIndex < 0) CurrentIndex = 0;
        }
        else
        {
            _items.Insert(CurrentIndex + 1, new QueueItem(track));
        }

        _shuffledOrder = null;
        RebuildShuffleIfNeeded();
        OnPropertyChanged(nameof(Items));
    }

    public void EnqueueLast(TrackDto track)
    {
        _items.Add(new QueueItem(track));
        _shuffledOrder = null;
        RebuildShuffleIfNeeded();
        OnPropertyChanged(nameof(Items));
    }

    public async Task<bool> NextAsync(CancellationToken ct = default)
    {
        if (_items.Count == 0 || CurrentIndex < 0)
            return false;

        if (RepeatMode == RepeatMode.One)
        {
            var cur = CurrentTrack;
            if (cur is null) return false;
            await _engine.PlayAsync(cur, ct);
            return true;
        }

        var nextIndex = GetNextIndex();
        if (nextIndex < 0)
            return false;

        CurrentIndex = nextIndex;
        OnPropertyChanged(nameof(CurrentTrack));

        await _engine.PlayAsync(_items[CurrentIndex].Track, ct);
        return true;
    }

    public async Task<bool> PreviousAsync(CancellationToken ct = default)
    {
        if (_items.Count == 0 || CurrentIndex < 0)
            return false;

        // If user is > 3s into track, "previous" often restarts
        if (_engine.PositionSeconds > 3)
        {
            await _engine.SeekAsync(0, ct);
            return true;
        }

        var prevIndex = GetPrevIndex();
        if (prevIndex < 0)
            return false;

        CurrentIndex = prevIndex;
        OnPropertyChanged(nameof(CurrentTrack));

        await _engine.PlayAsync(_items[CurrentIndex].Track, ct);
        return true;
    }

    public void ToggleShuffle()
    {
        ShuffleEnabled = !ShuffleEnabled;
        _shuffledOrder = null;
        RebuildShuffleIfNeeded();
    }

    public void CycleRepeatMode()
    {
        RepeatMode = RepeatMode switch
        {
            RepeatMode.Off => RepeatMode.All,
            RepeatMode.All => RepeatMode.One,
            _ => RepeatMode.Off
        };
    }
    
    public void SetShuffleEnabled(bool enabled)
    {
        if (ShuffleEnabled == enabled) return;
        ShuffleEnabled = enabled;
        _shuffledOrder = null;
        RebuildShuffleIfNeeded();
    }

    private void RebuildShuffleIfNeeded()
    {
        if (!ShuffleEnabled || _items.Count == 0)
        {
            _shuffledOrder = null;
            return;
        }

        _shuffledOrder = Enumerable.Range(0, _items.Count).ToList();

        // Fisher-Yates shuffle
        for (int i = _shuffledOrder.Count - 1; i > 0; i--)
        {
            int j = _rng.Next(i + 1);
            (_shuffledOrder[i], _shuffledOrder[j]) = (_shuffledOrder[j], _shuffledOrder[i]);
        }

        // keep current track first if possible
        if (CurrentIndex >= 0 && CurrentIndex < _items.Count)
        {
            var cur = CurrentIndex;
            _shuffledOrder.Remove(cur);
            _shuffledOrder.Insert(0, cur);
        }
    }

    private int GetNextIndex()
    {
        if (_items.Count == 0) return -1;

        if (ShuffleEnabled)
        {
            RebuildShuffleIfNeeded();
            if (_shuffledOrder is null || _shuffledOrder.Count == 0) return -1;

            // current position inside shuffled order
            var cur = CurrentIndex;
            var pos = _shuffledOrder.IndexOf(cur);
            var nextPos = pos + 1;

            if (nextPos < _shuffledOrder.Count)
                return _shuffledOrder[nextPos];

            // reached end
            return RepeatMode == RepeatMode.All ? _shuffledOrder[0] : -1;
        }

        // normal order
        var next = CurrentIndex + 1;
        if (next < _items.Count) return next;

        return RepeatMode == RepeatMode.All ? 0 : -1;
    }

    private int GetPrevIndex()
    {
        if (_items.Count == 0) return -1;

        if (ShuffleEnabled)
        {
            RebuildShuffleIfNeeded();
            if (_shuffledOrder is null || _shuffledOrder.Count == 0) return -1;

            var cur = CurrentIndex;
            var pos = _shuffledOrder.IndexOf(cur);
            var prevPos = pos - 1;

            if (prevPos >= 0)
                return _shuffledOrder[prevPos];

            return RepeatMode == RepeatMode.All ? _shuffledOrder[^1] : -1;
        }

        var prev = CurrentIndex - 1;
        if (prev >= 0) return prev;

        return RepeatMode == RepeatMode.All ? _items.Count - 1 : -1;
    }
    
    public bool ContainsTrack(int trackId)
        => _items.Any(x => x.Track.Id == trackId);
    
    public async Task<bool> JumpToAsync(int index, CancellationToken ct = default)
    {
        if (_items.Count == 0) return false;
        if (index < 0 || index >= _items.Count) return false;

        CurrentIndex = index;
        OnPropertyChanged(nameof(CurrentTrack));

        await _engine.PlayAsync(_items[CurrentIndex].Track, ct);
        return true;
    }
    
    public void RemoveTrack(int trackId)
    {
        var idx = -1;
        for (int i = 0; i < _items.Count; i++)
        {
            if (_items[i].Track.Id == trackId)
            {
                idx = i;
                break;
            }
        }

        if (idx >= 0)
            RemoveAt(idx); // uses your safe logic
    }

    public void RemoveAt(int index)
    {
        if (index < 0 || index >= _items.Count) return;

        var removingCurrent = index == CurrentIndex;

        _items.RemoveAt(index);

        if (_items.Count == 0)
        {
            CurrentIndex = -1;
            _shuffledOrder = null;
            OnPropertyChanged(nameof(CurrentTrack));
            return;
        }

        if (index < CurrentIndex) CurrentIndex--;

        if (removingCurrent)
        {
            // keep index in range, but do NOT auto-play (safe)
            if (CurrentIndex >= _items.Count) CurrentIndex = _items.Count - 1;
            OnPropertyChanged(nameof(CurrentTrack));
        }

        _shuffledOrder = null;
        RebuildShuffleIfNeeded();

        OnPropertyChanged(nameof(Items));
        OnPropertyChanged(nameof(CurrentTrack));
    }

    public void Move(int fromIndex, int toIndex)
    {
        if (fromIndex < 0 || fromIndex >= _items.Count) return;
        if (toIndex < 0 || toIndex >= _items.Count) return;
        if (fromIndex == toIndex) return;

        var item = _items[fromIndex];
        _items.RemoveAt(fromIndex);
        _items.Insert(toIndex, item);

        // Adjust CurrentIndex if needed
        if (CurrentIndex == fromIndex) CurrentIndex = toIndex;
        else if (fromIndex < CurrentIndex && toIndex >= CurrentIndex) CurrentIndex--;
        else if (fromIndex > CurrentIndex && toIndex <= CurrentIndex) CurrentIndex++;

        _shuffledOrder = null;
        RebuildShuffleIfNeeded();

        OnPropertyChanged(nameof(Items));
        OnPropertyChanged(nameof(CurrentTrack));
    }
    
    private async Task AutoAdvanceAsync()
    {
        // prevent re-entrancy (some audio backends may fire ended more than once)
        if (Interlocked.Exchange(ref _autoAdvanceInFlight, 1) == 1)
            return;

        try
        {
            if (_items.Count == 0 || CurrentIndex < 0)
                return;

            // RepeatOne => replay same track
            if (RepeatMode == RepeatMode.One)
            {
                var cur = CurrentTrack;
                if (cur is null) return;

                await _engine.PlayAsync(cur);
                return;
            }

            // RepeatAll / Off => move next (respect shuffle)
            var nextIndex = GetNextIndex();
            if (nextIndex < 0)
            {
                // End reached and RepeatMode.Off => stop here (already ended)
                return;
            }

            CurrentIndex = nextIndex;
            OnPropertyChanged(nameof(CurrentTrack));

            await _engine.PlayAsync(_items[CurrentIndex].Track);
        }
        catch
        {
            // swallow: auto-advance should never crash UI; your PlayerViewModel will show errors if playback fails
        }
        finally
        {
            Interlocked.Exchange(ref _autoAdvanceInFlight, 0);
        }
    }
}