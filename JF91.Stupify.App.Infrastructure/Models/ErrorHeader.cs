using System.Text.Json;

namespace JF91.Stupify.App.Infrastructure.Models;

public static class ErrorHeaderReader
{
    private sealed class ErrorHeader
    {
        public string? ErrorMessage { get; set; }
    }

    public static string? TryReadErrorMessage(HttpResponseMessage resp)
    {
        if (!resp.Headers.TryGetValues("ErrorMessage", out var values))
            return null;

        var raw = values.FirstOrDefault();
        if (string.IsNullOrWhiteSpace(raw))
            return null;

        try
        {
            var parsed = JsonSerializer.Deserialize<ErrorHeader>(raw, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });
            return parsed?.ErrorMessage;
        }
        catch
        {
            // If server changes format, fall back to raw
            return raw;
        }
    }
}