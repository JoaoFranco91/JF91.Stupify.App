namespace JF91.Stupify.App.Core.DTOs.Account;

public class AuthResponseDto
{
    public string Token { get; set; } = string.Empty;
    public UserDto User { get; set; } = new();
}