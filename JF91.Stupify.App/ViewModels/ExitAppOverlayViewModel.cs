using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JF91.Stupify.App.Core.Abstractions.App;

namespace JF91.Stupify.App.ViewModels;

public sealed partial class ExitAppOverlayViewModel : ViewModelBase
{
    private readonly IAppCloser _closer;

    [ObservableProperty] private bool _isOpen;

    public ExitAppOverlayViewModel(IAppCloser closer)
        => _closer = closer;

    public void Open() => IsOpen = true;

    [RelayCommand]
    public void Close() => IsOpen = false;

    [RelayCommand]
    public void ConfirmExit()
    {
        // close UI first (optional)
        IsOpen = false;
        _closer.ExitApp(
            true, 
            false, 
            true, 
            true
        );
    }
}