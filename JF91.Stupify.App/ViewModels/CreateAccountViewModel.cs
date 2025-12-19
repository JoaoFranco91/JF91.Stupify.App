using System;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JF91.Stupify.App.Core.Abstractions.Auth;
using JF91.Stupify.App.Core.Abstractions.Navigation;
using JF91.Stupify.App.Core.DTOs.Account;

namespace JF91.Stupify.App.ViewModels;

public sealed partial class CreateAccountViewModel : ViewModelBase
{
    private readonly IAuthApi _auth;
    private readonly INavigationService _nav;

    [ObservableProperty] private string _email = "";
    [ObservableProperty] private string _password = "";
    [ObservableProperty] private string _firstName = "";
    [ObservableProperty] private string _lastName = "";
    [ObservableProperty] private bool _isBusy;
    [ObservableProperty] private string? _error;

    public CreateAccountViewModel(IAuthApi auth, INavigationService nav)
    {
        _auth = auth;
        _nav = nav;
    }

    [RelayCommand]
    private void BackToLogin() => _nav.NavigateTo<LoginViewModel>();

    [RelayCommand]
    private async Task CreateAsync(CancellationToken ct = default)
    {
        if (IsBusy) return;

        Error = null;
        
        var firstName = FirstName?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(firstName))
        {
            Error = "Firstname is required.";
            return;
        }
        
        var lastName = LastName?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(lastName))
        {
            Error = "Lastname is required.";
            return;
        }

        var email = Email?.Trim() ?? "";
        if (string.IsNullOrWhiteSpace(email))
        {
            Error = "Email is required.";
            return;
        }

        if (string.IsNullOrWhiteSpace(Password) || Password.Length < 6)
        {
            Error = "Password must be at least 6 characters.";
            return;
        }

        IsBusy = true;
        try
        {
            var resp = await _auth.RegisterAsync(new RegisterUserRequestDto
            {
                Email = email,
                Password = Password,
                FirstName = string.IsNullOrWhiteSpace(FirstName) ? null : FirstName.Trim(),
                LastName = string.IsNullOrWhiteSpace(LastName) ? null : LastName.Trim(),
            }, ct);

            if (!resp.Success || resp.Data == null)
            {
                Error = resp.Message;
                return;
            }

            // go back to login on success
            _nav.NavigateTo<LoginViewModel>();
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
}
