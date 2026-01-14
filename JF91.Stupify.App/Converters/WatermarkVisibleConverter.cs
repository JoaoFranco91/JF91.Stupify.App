using System;
using System.Collections.Generic;
using System.Globalization;
using Avalonia.Data.Converters;

namespace JF91.Stupify.App.Converters;

public sealed class WatermarkVisibleConverter : IMultiValueConverter
{
    public object? Convert
    (
        IList<object?> values,
        Type targetType,
        object? parameter,
        CultureInfo culture
    )
    {
        var text = values.Count > 0 ? values[0] as string : null;
        var isFocused = values.Count > 1 && values[1] is bool b && b;

        // Show watermark only when empty
        return string.IsNullOrEmpty(text);
    }
}