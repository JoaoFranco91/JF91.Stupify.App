using System.Text;

namespace JF91.Stupify.App.Infrastructure.Extensions;

public static class QueryStringExtensions
{
    public static string Add(string path, params (string Key, object? Value)[] items)
    {
        var sb = new StringBuilder(path);
        var first = true;

        foreach (var (k, v) in items)
        {
            if (v is null) continue;

            sb.Append(first ? '?' : '&');
            first = false;

            sb.Append(Uri.EscapeDataString(k));
            sb.Append('=');
            sb.Append(Uri.EscapeDataString(v.ToString()!));
        }

        return sb.ToString();
    }
}