using System;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using JF91.Stupify.App.Core.Abstractions.Auth;
using JF91.Stupify.App.Core.Abstractions.Navigation;
using JF91.Stupify.App.Core.DTOs.Account;
using JF91.Stupify.App.Services;

namespace JF91.Stupify.App.ViewModels;

public sealed partial class ProfileViewModel : ViewModelBase
{
    private readonly AuthSession _session;
    private readonly IAuthApi _auth;
    private readonly INavigationService _nav;

    [ObservableProperty] private bool _isBusy;
    [ObservableProperty] private string? _error;
    [ObservableProperty] private string? _success;

    // Profile fields
    [ObservableProperty] private string _firstName = "";
    [ObservableProperty] private string _lastName = "";
    [ObservableProperty] private string _email = "";

    // Password fields
    [ObservableProperty] private string _currentPassword = "";
    [ObservableProperty] private string _newPassword = "";
    [ObservableProperty] private string _confirmNewPassword = "";

    public bool HasError => !string.IsNullOrWhiteSpace(Error);
    public bool HasSuccess => !string.IsNullOrWhiteSpace(Success);

    partial void OnErrorChanged(string? value) => OnPropertyChanged(nameof(HasError));
    partial void OnSuccessChanged(string? value) => OnPropertyChanged(nameof(HasSuccess));

    public ProfileViewModel(AuthSession session, IAuthApi auth, INavigationService nav)
    {
        _session = session;
        _auth = auth;
        _nav = nav;
    }

    public async Task EnsureLoadedAsync(CancellationToken ct = default)
    {
        // Prefer server as source of truth
        var me = await _auth.MeAsync(ct);
        if (me.Success && me.Data != null)
        {
            _session.SetCurrentUser(me.Data);
            FillFromUser(me.Data);
            return;
        }

        // fallback to session (still better than empty)
        if (_session.CurrentUser != null)
            FillFromUser(_session.CurrentUser);
        else
            Error = me.Message;
    }

    private void FillFromUser(UserDto u)
    {
        FirstName = u.FirstName ?? "";
        LastName  = u.LastName ?? "";
        Email     = u.Email ?? "";
    }

    [RelayCommand]
    private async Task SaveProfileAsync(CancellationToken ct = default)
    {
        if (IsBusy) return;
        Error = null; Success = null;

        if (string.IsNullOrWhiteSpace(Email) || !Email.Contains('@'))
        {
            Error = "Please enter a valid email.";
            return;
        }

        IsBusy = true;
        try
        {
            var resp = await _auth.UpdateProfileAsync(_session.CurrentUser.Id, new UpdateProfileRequestDto
            {
                FirstName = FirstName.Trim(),
                LastName  = LastName.Trim(),
                Email     = Email.Trim()
            }, ct);

            if (!resp.Success || resp.Data == null)
            {
                Error = resp.Message;
                return;
            }

            _session.SetCurrentUser(resp.Data);
            FillFromUser(resp.Data);

            Success = "Profile updated.";
        }
        catch (Exception ex) { Error = ex.Message; }
        finally { IsBusy = false; }
    }

    [RelayCommand]
    private async Task ChangePasswordAsync(CancellationToken ct = default)
    {
        if (IsBusy) return;
        Error = null; Success = null;

        if (string.IsNullOrWhiteSpace(CurrentPassword))
        {
            Error = "Enter your current password.";
            return;
        }

        if (string.IsNullOrWhiteSpace(NewPassword) || NewPassword.Length < 8)
        {
            Error = "New password must be at least 8 characters.";
            return;
        }

        if (NewPassword != ConfirmNewPassword)
        {
            Error = "New password confirmation does not match.";
            return;
        }

        IsBusy = true;
        try
        {
            var resp = await _auth.ChangePasswordAsync(new ChangePasswordRequestDto
            {
                CurrentPassword = CurrentPassword,
                NewPassword = NewPassword
            }, ct);

            if (!resp.Success)
            {
                Error = resp.Message;
                return;
            }

            // clear password fields
            CurrentPassword = "";
            NewPassword = "";
            ConfirmNewPassword = "";

            Success = "Password updated.";
        }
        catch (Exception ex) { Error = ex.Message; }
        finally { IsBusy = false; }
    }
    
    [RelayCommand]
    private async Task LogoutAsync()
    {
        await _session.LogoutAsync();
        _nav.NavigateTo<LoginViewModel>();
    }
}