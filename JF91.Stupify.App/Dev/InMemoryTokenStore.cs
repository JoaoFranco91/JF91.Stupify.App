using System.Threading;
using System.Threading.Tasks;
using JF91.Stupify.App.Core.Abstractions.Auth;
using JF91.Stupify.App.Core.Abstractions.Platform;

namespace JF91.Stupify.App.Dev;

public sealed class InMemoryTokenStore : ITokenStore
{
    private string? _token;

    public Task SaveAsync(string token, CancellationToken ct = default)
    {
        _token = token;
        return Task.CompletedTask;
    }

    public Task<string?> GetAsync(CancellationToken ct = default)
        => Task.FromResult(_token);

    public Task ClearAsync(CancellationToken ct = default)
    {
        _token = null;
        return Task.CompletedTask;
    }
}