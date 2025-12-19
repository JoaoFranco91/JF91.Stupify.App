using JF91.Stupify.App.Core.Abstractions.Platform;
using Foundation;
using UIKit;

namespace JF91.Stupify.App.iOS.Helpers;

public sealed class IosDeviceInfo : IDeviceInfo
{
    public string DeviceId { get; } =
        "ios-" + (UIDevice.CurrentDevice.IdentifierForVendor?.AsString() ?? "unknown");
}