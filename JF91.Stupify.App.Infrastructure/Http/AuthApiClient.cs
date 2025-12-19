using System.Net.Http.Json;
using JF91.Stupify.App.Core.Abstractions.Auth;
using JF91.Stupify.App.Core.DTOs.Account;
using JF91.Stupify.App.Core.Models;
using JF91.Stupify.App.Infrastructure.Extensions;

namespace JF91.Stupify.App.Infrastructure.Http;

public sealed class AuthApiClient : IAuthApi
{
    private readonly HttpClient _http;

    // routes (match your backend)
    private const string LoginRoute = "api/login";
    private const string MeRoute = "api/me";
    private const string LogoutRoute = "api/logout";

    public AuthApiClient(HttpClient http)
    {
        _http = http;
    }
    
    public Task<ServiceResponse<UserDto>> RegisterAsync(RegisterUserRequestDto request, CancellationToken ct = default)
        =>  ApiClient.PostAsync<UserDto>(_http, "api/create-account", request, ct);

    public Task<ServiceResponse<AuthResponseDto>> LoginAsync(LoginRequestDto request, CancellationToken ct = default)
        => ApiClient.PostAsync<AuthResponseDto>(_http, LoginRoute, request, ct);

    public Task<ServiceResponse<UserDto>> MeAsync(CancellationToken ct = default)
        => ApiClient.GetAsync<UserDto>(_http, MeRoute, ct);
    
    public Task<ServiceResponse<UserDto>> UpdateProfileAsync(int userId, UpdateProfileRequestDto req, CancellationToken ct = default)
        => ApiClient.PutAsync<UserDto>(_http, $"api/update", req, ct);
    
    public Task<ServiceResponse<bool>> ChangePasswordAsync(ChangePasswordRequestDto req, CancellationToken ct = default)
        => ApiClient.PutAsync<bool>(_http, "api/account/password", req, ct);

    public Task<ServiceResponse<string>> LogoutAsync(CancellationToken ct = default)
        => ApiClient.GetAsync<string>(_http, LogoutRoute, ct); // or PostAsync if your backend uses POST
}