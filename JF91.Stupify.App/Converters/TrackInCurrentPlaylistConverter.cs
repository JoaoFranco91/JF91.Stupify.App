using System;
using System.Collections.Generic;
using System.Globalization;
using Avalonia.Data.Converters;
using JF91.Stupify.App.ViewModels;

namespace JF91.Stupify.App.Converters;


public sealed class TrackInCurrentPlaylistConverter : IMultiValueConverter
{
    public object? Convert
    (
        IList<object?> values,
        Type targetType,
        object? parameter,
        CultureInfo culture
    )
    {
        // Expect: [0] TrackId (int or long), [1] PlaylistDetailsViewModel, [2] Version (ignored, used only to re-trigger)
        if (values.Count < 2) return false;

        // TrackId can be int or long (your DTO is long)
        long trackId = values[0] switch
        {
            int i  => i,
            long l => l,
            _      => -1
        };

        if (trackId <= 0) return false;
        if (values[1] is not PlaylistDetailsViewModel details) return false;

        // values[2] may exist (PlaylistTracksVersion) - not used, just forces reevaluation
        return details.ContainsTrackInCurrentPlaylist(trackId);
    }
}