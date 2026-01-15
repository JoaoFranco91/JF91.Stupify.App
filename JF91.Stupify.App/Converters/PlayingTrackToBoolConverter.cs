using System;
using System.Collections.Generic;
using System.Globalization;
using Avalonia.Data.Converters;

namespace JF91.Stupify.App.Converters;

public sealed class PlayingTrackToBoolConverter : IMultiValueConverter
{
    public bool Invert { get; set; } = false;

    public object? Convert(IList<object?> values, Type targetType, object? parameter, CultureInfo culture)
    {
        if (values.Count < 2) return Invert ? true : false;

        var currentId = values[0]?.ToString();
        var rowId = values[1]?.ToString();

        var isPlayingRow =
            !string.IsNullOrWhiteSpace(currentId) &&
            !string.IsNullOrWhiteSpace(rowId) &&
            string.Equals(currentId, rowId, StringComparison.Ordinal);

        return Invert ? !isPlayingRow : isPlayingRow;
    }
}