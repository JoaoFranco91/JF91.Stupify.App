namespace JF91.Stupify.App.Core.Abstractions.Auth;

public interface ITokenStore
{
    Task SaveAsync(string token, CancellationToken ct = default);
    Task<string?> GetAsync(CancellationToken ct = default);
    Task ClearAsync(CancellationToken ct = default);
}