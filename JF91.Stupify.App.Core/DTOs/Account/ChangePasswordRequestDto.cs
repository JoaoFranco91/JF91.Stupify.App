namespace JF91.Stupify.App.Core.DTOs.Account;

public class ChangePasswordRequestDto
{
    public string CurrentPassword { get; set; } = "";
    public string NewPassword { get; set; } = "";
}