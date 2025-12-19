using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using JF91.Stupify.App.Core.Abstractions.Navigation;

namespace JF91.Stupify.App.ViewModels;

public sealed partial class AppHostViewModel : ViewModelBase
{
    private readonly INavigationService _nav;

    public AppHostViewModel(INavigationService nav)
    {
        _nav = nav;

        // Forward "CurrentViewModel" changes to the Host VM
        if (_nav is INotifyPropertyChanged npc)
        {
            npc.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(INavigationService.CurrentViewModel) ||
                    e.PropertyName == "CurrentViewModel")
                {
                    OnPropertyChanged(nameof(CurrentViewModel));
                }
            };
        }
    }

    public object? CurrentViewModel => _nav.CurrentViewModel;
}