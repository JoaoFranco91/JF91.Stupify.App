using System;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JF91.Stupify.App.Core.Abstractions.Navigation;
using JF91.Stupify.App.Core.Abstractions.Sharing;
using JF91.Stupify.App.Core.DTOs.Account;
using JF91.Stupify.App.Services;

namespace JF91.Stupify.App.ViewModels;

public sealed partial class LoginViewModel : ViewModelBase
{
    private readonly AuthSession _session;
    private readonly INavigationService _nav;
    private readonly IDeepLinkRouter _deepLinks;

    [ObservableProperty] private string _email = "joaofranco1991@gmail.com";
    [ObservableProperty] private string _password = "ChangeMe!";
    [ObservableProperty] private bool _isBusy;
    [ObservableProperty] private string? _error;

    public bool HasError => !string.IsNullOrWhiteSpace(Error);

    partial void OnErrorChanged(string? value)
        => OnPropertyChanged(nameof(HasError));

    public LoginViewModel(AuthSession session, INavigationService nav, IDeepLinkRouter deepLinks)
    {
        _session = session;
        _nav = nav;
        _deepLinks = deepLinks;
    }

    [RelayCommand]
    private async Task LoginAsync()
    {
        Error = null;

        if (string.IsNullOrWhiteSpace(Email) || !Email.Contains('@'))
        {
            Error = "Please enter a valid email.";
            return;
        }

        if (string.IsNullOrWhiteSpace(Password) || Password.Length < 8)
        {
            Error = "Password must be at least 8 characters.";
            return;
        }

        IsBusy = true;

        try
        {
            var resp = await _session.LoginAsync(new LoginRequestDto
            {
                Email = Email.Trim(),
                Password = Password
            });
            
            if (!resp.Success || resp.Data is null)
            {
                Error = string.IsNullOrWhiteSpace(resp.Message) ? "Login failed." : resp.Message;
                return;
            }

            // ✅ Navigate to Shell
            _nav.NavigateTo<ShellViewModel>();

            // ✅ Start shell init (loads tabs + processes pending deep links inside Start())
            if (_nav.CurrentViewModel is ShellViewModel shell)
                shell.Start();

            // ✅ Also explicitly try processing pending deep link now (covers cases where Start() hasn't run yet)
            await _deepLinks.TryProcessPendingAsync();
        }
        catch (Exception ex)
        {
            Error = ex.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }
    
    [RelayCommand]
    private void GoCreateAccount()
    {
        _nav.NavigateTo<CreateAccountViewModel>();
    }
}