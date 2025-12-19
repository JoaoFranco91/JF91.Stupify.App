using System.Collections.Generic;
using System.ComponentModel;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.Input;
using JF91.Stupify.App.Core.Abstractions.Playback;
using JF91.Stupify.App.Core.Models;

namespace JF91.Stupify.App.ViewModels;

public sealed partial class UpNextViewModel : ViewModelBase
{
    private readonly IPlaybackQueue _queue;

    public IReadOnlyList<QueueItem> Items => _queue.Items;
    public int CurrentIndex => _queue.CurrentIndex;

    public UpNextViewModel(IPlaybackQueue queue)
    {
        _queue = queue;

        if (_queue is INotifyPropertyChanged npc)
        {
            npc.PropertyChanged += (_, __) =>
            {
                OnPropertyChanged(nameof(Items));
                OnPropertyChanged(nameof(CurrentIndex));
            };
        }
    }

    [RelayCommand]
    private Task PlayAtAsync(QueueItem item, CancellationToken ct = default)
    {
        var idx = IndexOf(item);
        return idx < 0 ? Task.CompletedTask : _queue.JumpToAsync(idx, ct);
    }

    [RelayCommand]
    private void Remove(QueueItem item)
    {
        var idx = IndexOf(item);
        if (idx >= 0) _queue.RemoveAt(idx);
    }

    [RelayCommand]
    private void MoveUp(QueueItem item)
    {
        var idx = IndexOf(item);
        if (idx > 0) _queue.Move(idx, idx - 1);
    }

    [RelayCommand]
    private void MoveDown(QueueItem item)
    {
        var idx = IndexOf(item);
        if (idx >= 0 && idx < _queue.Items.Count - 1) _queue.Move(idx, idx + 1);
    }

    [RelayCommand]
    private void Clear() => _queue.Clear();
    
    private int IndexOf(QueueItem item)
    {
        var items = _queue.Items;
        for (int i = 0; i < items.Count; i++)
            if (ReferenceEquals(items[i], item) || items[i].Track.Id == item.Track.Id)
                return i;

        return -1;
    }
}
