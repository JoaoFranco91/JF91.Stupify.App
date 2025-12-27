using System;
using System.Globalization;
using Avalonia.Data;
using Avalonia.Data.Converters;

namespace JF91.Stupify.App.Converters;

public sealed class BoolToClassConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var isTrue = value is bool b && b;
        var className = parameter?.ToString() ?? "Playing";
        return isTrue ? className : string.Empty;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => BindingOperations.DoNothing;
}

