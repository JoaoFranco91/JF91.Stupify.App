using System;
using System.Collections.Generic;
using System.Globalization;
using Avalonia.Data.Converters;

namespace JF91.Stupify.App.Converters;

public sealed class PlayingTrackAndIsPlayingToOpacityConverter : IMultiValueConverter
{
    public double TrueValue { get; set; } = 1.0;
    public double FalseValue { get; set; } = 0.0;
    public bool Invert { get; set; } = false;

    public object? Convert(IList<object?> values, Type targetType, object? parameter, CultureInfo culture)
    {
        // expected: [0]=currentTrackId, [1]=rowTrackId, [2]=isPlaying
        if (values.Count < 3) return FalseValue;

        var currentId = values[0]?.ToString();
        var rowId = values[1]?.ToString();

        var isPlaying = values[2] is bool b && b;

        var isPlayingRow =
            !string.IsNullOrWhiteSpace(currentId) &&
            !string.IsNullOrWhiteSpace(rowId) &&
            string.Equals(currentId, rowId, StringComparison.Ordinal);

        var active = isPlayingRow && isPlaying;

        if (Invert) active = !active;

        return active ? TrueValue : FalseValue;
    }
}