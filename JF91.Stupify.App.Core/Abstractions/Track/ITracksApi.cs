using JF91.Stupify.App.Core.DTOs.Track;
using JF91.Stupify.App.Core.Models;

namespace JF91.Stupify.App.Core.Abstractions.Track;

public interface ITracksApi
{
    Task<ServiceResponse<List<TrackDto>>> ListAsync(TrackListRequestDto request, CancellationToken ct = default);
    Task<ServiceResponse<TrackDto>> GetByIdAsync(int id, CancellationToken ct = default);
}