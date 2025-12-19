using System.Threading;
using System.Threading.Tasks;
using Android.Content;
using JF91.Stupify.App.Core.Abstractions.Auth;

namespace JF91.Stupify.App.Android;

public sealed class AndroidTokenStore : ITokenStore
{
    private const string PrefName = "stupify_auth";
    private const string Key = "jwt";

    private readonly ISharedPreferences _prefs;

    public AndroidTokenStore(Context context)
    {
        _prefs = context.GetSharedPreferences(PrefName, FileCreationMode.Private)!;
    }

    public Task SaveAsync(string token, CancellationToken ct = default)
    {
        _prefs.Edit()!.PutString(Key, token).Commit();
        return Task.CompletedTask;
    }

    public Task<string?> GetAsync(CancellationToken ct = default)
        => Task.FromResult(_prefs.GetString(Key, null));

    public Task ClearAsync(CancellationToken ct = default)
    {
        _prefs.Edit()!.Remove(Key).Commit();
        return Task.CompletedTask;
    }
}