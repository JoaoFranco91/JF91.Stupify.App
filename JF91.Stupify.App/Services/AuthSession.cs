using System.Threading;
using System.Threading.Tasks;
using JF91.Stupify.App.Core.Abstractions.Auth;
using JF91.Stupify.App.Core.Abstractions.Platform;
using JF91.Stupify.App.Core.DTOs.Account;
using JF91.Stupify.App.Core.Models;

namespace JF91.Stupify.App.Services;

public sealed class AuthSession
{
    private readonly IAuthApi _authApi;
    private readonly ITokenStore _tokens;

    public UserDto? CurrentUser { get; private set; }
    public bool IsAuthenticated => CurrentUser is not null;

    public AuthSession(IAuthApi authApi, ITokenStore tokens)
    {
        _authApi = authApi;
        _tokens = tokens;
    }

    public async Task<bool> TryAutoLoginAsync(CancellationToken ct = default)
    {
        var token = await _tokens.GetAsync(ct);
        if (string.IsNullOrWhiteSpace(token))
            return false;

        var me = await _authApi.MeAsync(ct);
        if (!me.Success || me.Data is null)
        {
            // token invalid/expired → clear it
            await _tokens.ClearAsync(ct);
            return false;
        }

        CurrentUser = me.Data;
        return true;
    }

    public async Task<ServiceResponse<AuthResponseDto>> LoginAsync(LoginRequestDto request, CancellationToken ct = default)
    {
        var resp = await _authApi.LoginAsync(request, ct);

        if (resp.Success && resp.Data is not null && !string.IsNullOrWhiteSpace(resp.Data.Token))
        {
            await _tokens.SaveAsync(resp.Data.Token, ct);
            CurrentUser = resp.Data.User;
        }

        return resp;
    }

    public async Task LogoutAsync(CancellationToken ct = default)
    {
        try { await _authApi.LogoutAsync(ct); } catch { /* ignore */ }

        CurrentUser = null;
        await _tokens.ClearAsync(ct);
    }
    
    public void SetCurrentUser(UserDto user) => CurrentUser = user;
}