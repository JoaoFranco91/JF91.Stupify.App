using JF91.Stupify.App.Core.DTOs.Account;
using JF91.Stupify.App.Core.Models;

namespace JF91.Stupify.App.Core.Abstractions.Auth;

public interface IAuthApi
{
    Task<ServiceResponse<UserDto>> RegisterAsync(RegisterUserRequestDto request, CancellationToken ct = default);
    Task<ServiceResponse<AuthResponseDto>> LoginAsync(LoginRequestDto request, CancellationToken ct = default);
    Task<ServiceResponse<UserDto>> MeAsync(CancellationToken ct = default);
    Task<ServiceResponse<UserDto>> UpdateProfileAsync(int userId, UpdateProfileRequestDto req, CancellationToken ct = default);
    Task<ServiceResponse<bool>> ChangePasswordAsync(ChangePasswordRequestDto req, CancellationToken ct = default);
    Task<ServiceResponse<string>> LogoutAsync(CancellationToken ct = default);
}