using CommunityToolkit.Mvvm.ComponentModel;

namespace JF91.Stupify.App.ViewModels;

public partial class MainViewModel : ViewModelBase
{
    [ObservableProperty]
    private string _greeting = "Welcome to Avalonia!";
}