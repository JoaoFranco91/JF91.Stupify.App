namespace JF91.Stupify.App.Core.Models;

public sealed record LoginRequest(string Email, string Password);

public sealed record LoginResponse(string AccessToken);