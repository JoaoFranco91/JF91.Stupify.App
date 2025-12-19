using JF91.Stupify.App.Core.Abstractions.Platform;
using AndroidProvider = Android.Provider;
using AndroidContent = Android.Content;

namespace JF91.Stupify.App.Android.Helpers;

public sealed class AndroidDeviceInfo : IDeviceInfo
{
    public string DeviceId { get; }

    public AndroidDeviceInfo(AndroidContent.Context ctx)
    {
        // good enough for dev; later we can store our own GUID in preferences
        var id = AndroidProvider.Settings.Secure.GetString(ctx.ContentResolver, AndroidProvider.Settings.Secure.AndroidId);
        DeviceId = string.IsNullOrWhiteSpace(id) ? "android-unknown" : $"android-{id}";
    }
}