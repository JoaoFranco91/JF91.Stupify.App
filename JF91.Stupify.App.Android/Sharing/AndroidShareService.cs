using System.Threading;
using System.Threading.Tasks;
using Android.Content;
using JF91.Stupify.App.Core.Abstractions.Sharing;

namespace JF91.Stupify.App.Android.Sharing;

public sealed class AndroidShareService : IShareService
{
    private readonly Context _context;

    public AndroidShareService(Context context)
    {
        // Use ApplicationContext to avoid leaking an Activity
        _context = context.ApplicationContext;
    }

    public Task ShareTextAsync(string text, string? title = null, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(text))
            return Task.CompletedTask;

        var send = new Intent(Intent.ActionSend);
        send.SetType("text/plain");
        send.PutExtra(Intent.ExtraText, text);

        if (!string.IsNullOrWhiteSpace(title))
            send.PutExtra(Intent.ExtraSubject, title);

        var chooserTitle = title ?? "Share";
        var chooser = Intent.CreateChooser(send, chooserTitle);

        // Required when starting from ApplicationContext
        chooser.AddFlags(ActivityFlags.NewTask);

        try
        {
            _context.StartActivity(chooser);
        }
        catch
        {
            // best effort: never crash UI
        }

        return Task.CompletedTask;
    }

    public Task CopyToClipboardAsync(string text, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(text))
            return Task.CompletedTask;

        try
        {
            var clipboard = (ClipboardManager?)_context.GetSystemService(Context.ClipboardService);
            if (clipboard is null) return Task.CompletedTask;

            var clip = ClipData.NewPlainText("link", text);
            clipboard.PrimaryClip = clip;
        }
        catch
        {
            // ignore
        }

        return Task.CompletedTask;
    }
}