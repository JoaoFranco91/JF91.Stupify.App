using JF91.Stupify.App.Core.Models;

namespace JF91.Stupify.App.Core.Abstractions.Library;

public interface ILibraryApi
{
    Task<ServiceResponse<string>> ScanAsync(CancellationToken ct = default);
    Task<ServiceResponse<string>> CleanupAsync(DateTimeOffset scanStartedAtUtc, CancellationToken ct = default);
}