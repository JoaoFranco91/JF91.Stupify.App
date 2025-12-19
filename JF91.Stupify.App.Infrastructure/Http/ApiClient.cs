using System.Net.Http.Json;
using JF91.Stupify.App.Core.Models;
using JF91.Stupify.App.Infrastructure.Models;

namespace JF91.Stupify.App.Infrastructure.Http;

internal static class ApiClient
{
    public static async Task<ServiceResponse<T>> PostAsync<T>(
        HttpClient http,
        string url,
        object body,
        CancellationToken ct)
    {
        using var resp = await http.PostAsJsonAsync(url, body, ct);
        return await ReadServiceResponse<T>(resp, ct);
    }

    public static async Task<ServiceResponse<T>> PutAsync<T>(
        HttpClient http,
        string route,
        object body,
        CancellationToken ct = default)
    {
        return await SendJsonAsync<T>(http, HttpMethod.Put, route, body, ct);
    }

    public static async Task<ServiceResponse<T>> GetAsync<T>(
        HttpClient http,
        string url,
        CancellationToken ct)
    {
        using var resp = await http.GetAsync(url, ct);
        return await ReadServiceResponse<T>(resp, ct);
    }
    
    public static Task<ServiceResponse<T>> DeleteAsync<T>(
        HttpClient http,
        string route,
        object? body = null,
        CancellationToken ct = default)
    {
        return SendJsonAsync<T>(http, HttpMethod.Delete, route, body: body, ct);
    }

    private static async Task<ServiceResponse<T>> SendJsonAsync<T>(
        HttpClient http,
        HttpMethod method,
        string route,
        object? body,
        CancellationToken ct)
    {
        using var req = new HttpRequestMessage(method, route);

        if (body is not null)
            req.Content = JsonContent.Create(body);

        using var resp = await http.SendAsync(req, ct);

        // IMPORTANT: use the same reader (header + fallback) everywhere
        return await ReadServiceResponse<T>(resp, ct);
    }

    private static async Task<ServiceResponse<T>> ReadServiceResponse<T>(
        HttpResponseMessage resp,
        CancellationToken ct)
    {
        ServiceResponse<T>? payload = null;

        try
        {
            payload = await resp.Content.ReadFromJsonAsync<ServiceResponse<T>>(cancellationToken: ct);
        }
        catch
        {
            // ignore and build fallback
        }

        if (payload is not null)
            return payload;

        var msg =
            ErrorHeaderReader.TryReadErrorMessage(resp)
            ?? resp.ReasonPhrase
            ?? "Request failed";

        return new ServiceResponse<T>
        {
            Success = false,
            StatusCode = resp.StatusCode,
            Message = msg,
            Data = default
        };
    }
}
