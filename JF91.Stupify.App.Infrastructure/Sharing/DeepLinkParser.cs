using System.Web;
using JF91.Stupify.App.Core.Enums;
using JF91.Stupify.App.Core.Models;

namespace JF91.Stupify.App.Infrastructure.Sharing;

public static class DeepLinkParser
{
    public const string Scheme = "stupify";

    public static bool TryParse(string? raw, out DeepLinkRequest req)
    {
        req = new DeepLinkRequest(DeepLinkTarget.Unknown, Raw: raw);

        if (string.IsNullOrWhiteSpace(raw))
            return false;

        if (!Uri.TryCreate(raw, UriKind.Absolute, out var uri))
            return false;

        if (!string.Equals(uri.Scheme, Scheme, StringComparison.OrdinalIgnoreCase))
            return false;

        // Examples we accept:
        //  - stupify://track/123
        //  - stupify://track?id=123
        //  - stupify://playlist/55?token=...
        //  - stupify://playlist?id=55&jt=...
        var host = (uri.Host ?? "").Trim().ToLowerInvariant();
        var path = (uri.AbsolutePath ?? "").Trim('/');

        // Parse query parameters (portable: no HttpUtility dependency)
        var qs = ParseQuery(uri.Query);

        // Read ID from either:
        //  - path segment (/123)
        //  - query string (?id=123)
        int id = 0;

        if (!string.IsNullOrWhiteSpace(path))
            int.TryParse(path, out id);

        if (id <= 0 && qs.TryGetValue("id", out var idStr))
            int.TryParse(idStr, out id);

        // MVP2: token comes from "jt" (join token), but accept legacy "token" too
        string? token = null;
        if (qs.TryGetValue("jt", out var jt) && !string.IsNullOrWhiteSpace(jt))
            token = jt;
        else if (qs.TryGetValue("token", out var legacy) && !string.IsNullOrWhiteSpace(legacy))
            token = legacy;

        switch (host)
        {
            case "track" when id > 0:
                req = new DeepLinkRequest(
                    DeepLinkTarget.Track,
                    TrackId: id,
                    Raw: raw
                );
                return true;

            case "playlist" when id > 0:
                req = new DeepLinkRequest(
                    DeepLinkTarget.Playlist,
                    PlaylistId: id,
                    Token: token,
                    Raw: raw
                );
                return true;

            default:
                return false;
        }
    }

    // Minimal query parser:
    // input: "?id=55&jt=ABC"
    // output: { ["id"]="55", ["jt"]="ABC" }
    private static Dictionary<string, string> ParseQuery(string? query)
    {
        var dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        if (string.IsNullOrWhiteSpace(query))
            return dict;

        var q = query;
        if (q.StartsWith("?", StringComparison.Ordinal))
            q = q.Substring(1);

        if (q.Length == 0)
            return dict;

        var parts = q.Split('&', StringSplitOptions.RemoveEmptyEntries);
        foreach (var part in parts)
        {
            var idx = part.IndexOf('=');
            if (idx <= 0)
            {
                // key without value
                var keyOnly = Uri.UnescapeDataString(part);
                if (!dict.ContainsKey(keyOnly))
                    dict[keyOnly] = "";
                continue;
            }

            var key = Uri.UnescapeDataString(part.Substring(0, idx));
            var val = Uri.UnescapeDataString(part.Substring(idx + 1));

            if (!dict.ContainsKey(key))
                dict[key] = val;
        }

        return dict;
    }
}