using System;
using System.Collections.Generic;
using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media;

namespace JF91.Stupify.App.Converters;

public sealed class PlayingTrackToBrushConverter : IMultiValueConverter
{
    public IBrush Normal { get; set; } = Brushes.White;
    public IBrush Playing { get; set; } = Brushes.Gold;

    public object? Convert(IList<object?> values, Type targetType, object? parameter, CultureInfo culture)
    {
        if (values.Count < 2) return Normal;

        var currentId = values[0]?.ToString();
        var rowId = values[1]?.ToString();

        if (string.IsNullOrWhiteSpace(currentId) || string.IsNullOrWhiteSpace(rowId))
            return Normal;

        return currentId == rowId ? Playing : Normal;
    }
}
