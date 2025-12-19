namespace JF91.Stupify.App.Core.Abstractions.Navigation;

public interface INavigationService
{
    object? CurrentViewModel { get; }

    void NavigateTo<TViewModel>() where TViewModel : notnull;
    void NavigateTo(object viewModel);
    
    bool CanGoBack { get; }
    void GoBack();
}