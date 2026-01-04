using JF91.Stupify.App.Core.Models;

namespace JF91.Stupify.App.ViewModels;

public sealed class UpNextRowViewModel
{
    public QueueItem Item { get; }
    public TrackRowViewModel Row { get; }

    public UpNextRowViewModel(QueueItem item, TrackRowViewModel row)
    {
        Item = item;
        Row = row;
    }
}