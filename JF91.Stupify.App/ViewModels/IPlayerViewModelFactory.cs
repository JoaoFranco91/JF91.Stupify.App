using JF91.Stupify.App.Core.DTOs.Track;

namespace JF91.Stupify.App.ViewModels;

public interface IPlayerViewModelFactory
{
    PlayerViewModel Create(TrackDto track);
}