using System.Threading;
using System.Threading.Tasks;
using Foundation;
using JF91.Stupify.App.Core.Abstractions.Auth;

namespace JF91.Stupify.App.iOS;

public sealed class IosTokenStore : ITokenStore
{
    private const string Key = "stupify.jwt";

    public Task SaveAsync(string token, CancellationToken ct = default)
    {
        NSUserDefaults.StandardUserDefaults.SetString(token, Key);
        NSUserDefaults.StandardUserDefaults.Synchronize();
        return Task.CompletedTask;
    }

    public Task<string?> GetAsync(CancellationToken ct = default)
        => Task.FromResult(NSUserDefaults.StandardUserDefaults.StringForKey(Key));

    public Task ClearAsync(CancellationToken ct = default)
    {
        NSUserDefaults.StandardUserDefaults.RemoveObject(Key);
        NSUserDefaults.StandardUserDefaults.Synchronize();
        return Task.CompletedTask;
    }
}