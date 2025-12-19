using System.Net;

namespace JF91.Stupify.App.Core.Models;

public sealed class ServiceResponse<T>
{
    public T? Data { get; set; }
    public bool Success { get; set; }
    public HttpStatusCode StatusCode { get; set; }
    public string Message { get; set; } = string.Empty;
}