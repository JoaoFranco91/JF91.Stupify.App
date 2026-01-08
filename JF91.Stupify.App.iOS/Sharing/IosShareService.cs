using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Foundation;
using JF91.Stupify.App.Core.Abstractions.Sharing;
using UIKit;

namespace JF91.Stupify.App.iOS.Sharing;

public sealed class IosShareService : IShareService
{
    public Task ShareTextAsync(string text, string? title = null, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(text))
            return Task.CompletedTask;

        // iOS share UI must be presented on main thread
        UIApplication.SharedApplication.BeginInvokeOnMainThread(() =>
        {
            try
            {
                var items = new NSObject[] { new NSString(text) };

                var vc = new UIActivityViewController(items, null);

                // Optional: set subject (some share targets use this)
                if (!string.IsNullOrWhiteSpace(title))
                {
                    vc.SetValueForKey(new NSString(title), new NSString("subject"));
                }

                // iPad requires a popover anchor to avoid crash
                if (vc.PopoverPresentationController != null)
                {
                    var presenter = GetTopViewController();
                    if (presenter?.View != null)
                    {
                        vc.PopoverPresentationController.SourceView = presenter.View;
                        vc.PopoverPresentationController.SourceRect = presenter.View.Bounds;
                        vc.PopoverPresentationController.PermittedArrowDirections = 0;
                    }
                }

                var top = GetTopViewController();
                if (top == null)
                    return;

                top.PresentViewController(vc, true, null);
            }
            catch
            {
                // best-effort: never crash UI
            }
        });

        return Task.CompletedTask;
    }

    public Task CopyToClipboardAsync(string text, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(text))
            return Task.CompletedTask;

        UIApplication.SharedApplication.BeginInvokeOnMainThread(() =>
        {
            try
            {
                UIPasteboard.General.String = text;
            }
            catch
            {
                // ignore
            }
        });

        return Task.CompletedTask;
    }

    // -----------------------------
    // Helpers: find a view controller
    // -----------------------------
    private static UIViewController? GetTopViewController()
    {
        try
        {
            var root = GetRootViewController();
            if (root == null) return null;

            return GetTopFrom(root);
        }
        catch
        {
            return null;
        }
    }

    private static UIViewController? GetRootViewController()
    {
        // iOS 13+ uses scenes; KeyWindow is often null.
        var window = UIApplication.SharedApplication
            .ConnectedScenes
            .OfType<UIWindowScene>()
            .SelectMany(s => s.Windows)
            .FirstOrDefault(w => w.IsKeyWindow)
            ?? UIApplication.SharedApplication.Windows.FirstOrDefault(w => w.IsKeyWindow)
            ?? UIApplication.SharedApplication.Windows.FirstOrDefault();

        return window?.RootViewController;
    }

    private static UIViewController GetTopFrom(UIViewController vc)
    {
        // Presented modal?
        if (vc.PresentedViewController != null)
            return GetTopFrom(vc.PresentedViewController);

        // UINavigationController stack top
        if (vc is UINavigationController nav && nav.VisibleViewController != null)
            return GetTopFrom(nav.VisibleViewController);

        // UITabBarController selected
        if (vc is UITabBarController tab && tab.SelectedViewController != null)
            return GetTopFrom(tab.SelectedViewController);

        return vc;
    }
}