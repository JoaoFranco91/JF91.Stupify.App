using System.ComponentModel;
using JF91.Stupify.App.Core.DTOs.Track;
using JF91.Stupify.App.Core.Enums;
using JF91.Stupify.App.Core.Models;

namespace JF91.Stupify.App.Core.Abstractions.Playback;

public interface IPlaybackQueue : INotifyPropertyChanged
{
    event EventHandler? QueueChanged;
    
    IReadOnlyList<QueueItem> Items { get; }
    int CurrentIndex { get; }
    TrackDto? CurrentTrack { get; }

    bool ShuffleEnabled { get; }
    RepeatMode RepeatMode { get; set; }

    // Replace current queue and start playing at a given index
    Task PlayQueueAsync(IReadOnlyList<TrackDto> tracks, int startIndex, CancellationToken ct = default);

    // Convenience: replace queue with single track and play
    Task PlaySingleAsync(TrackDto track, CancellationToken ct = default);

    // Queue management
    void Clear();
    void EnqueueNext(TrackDto track);
    void EnqueueLast(TrackDto track);

    // Navigation
    Task<bool> NextAsync(CancellationToken ct = default);
    Task<bool> PreviousAsync(CancellationToken ct = default);

    // Modes
    void ToggleShuffle();

    void SetShuffleEnabled(bool enabled);
    void CycleRepeatMode();
    
    bool ContainsTrack(int trackId);
    Task<bool> JumpToAsync(int index, CancellationToken ct = default);
    void RemoveTrack(int trackId);
    void RemoveAt(int index);
    void Move(int fromIndex, int toIndex);
}