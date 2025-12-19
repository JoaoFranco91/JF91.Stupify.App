using System.ComponentModel.DataAnnotations;

namespace JF91.Stupify.App.Core.DTOs.Account;

public class UserDto
{
    public int Id { get; set; }

    [Required, MaxLength(256)]
    public string FirstName { get; set; } = string.Empty;

    [Required, MaxLength(256)]
    public string LastName { get; set; } = string.Empty;

    [Required, EmailAddress, MaxLength(320)]
    public string Email { get; set; } = string.Empty;

    public DateTimeOffset? CreatedAt { get; set; }
}