using System.Net.Http.Json;
using System.Text.Json;
using JF91.Stupify.App.Core.Models;

namespace JF91.Stupify.App.Infrastructure.Extensions;

public static class HttpResponseExtensions
{
    public static async Task<ServiceResponse<T>> ReadServiceResponseAsync<T>(this HttpResponseMessage resp, CancellationToken ct)
    {
        ServiceResponse<T>? body = null;

        try
        {
            body = await resp.Content.ReadFromJsonAsync<ServiceResponse<T>>(cancellationToken: ct);
        }
        catch
        {
            // ignore and fallback
        }

        if (body is not null)
            return body;

        // Fallback to header message if available
        var headerMsg = TryGetErrorHeader(resp);

        return new ServiceResponse<T>
        {
            Success = resp.IsSuccessStatusCode,
            StatusCode = (System.Net.HttpStatusCode)resp.StatusCode,
            Message = headerMsg ?? resp.ReasonPhrase ?? "HTTP error",
            Data = default
        };
    }

    private static string? TryGetErrorHeader(HttpResponseMessage resp)
    {
        if (!resp.Headers.TryGetValues("ErrorMessage", out var values))
            return null;

        var raw = values.FirstOrDefault();
        if (string.IsNullOrWhiteSpace(raw))
            return null;

        // raw is JSON: {"errorMessage":"..."}
        try
        {
            using var doc = JsonDocument.Parse(raw);
            if (doc.RootElement.TryGetProperty("errorMessage", out var em))
                return em.GetString();
        }
        catch { /* ignore */ }

        return raw; // fallback: return raw JSON
    }
}