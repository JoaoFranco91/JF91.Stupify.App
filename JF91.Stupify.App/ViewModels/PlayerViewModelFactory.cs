using System;
using JF91.Stupify.App.Core.DTOs.Track;
using Microsoft.Extensions.DependencyInjection;

namespace JF91.Stupify.App.ViewModels;

public sealed class PlayerViewModelFactory : IPlayerViewModelFactory
{
    private readonly IServiceProvider _sp;
    public PlayerViewModelFactory(IServiceProvider sp) => _sp = sp;

    public PlayerViewModel Create(TrackDto track)
    {
        var vm = _sp.GetRequiredService<PlayerViewModel>();
        vm.SetTrack(track);
        return vm;
    }
}