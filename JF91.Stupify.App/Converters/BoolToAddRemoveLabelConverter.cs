using System;
using System.Globalization;
using Avalonia.Data.Converters;

namespace JF91.Stupify.App.Converters;

public sealed class BoolToAddRemoveLabelConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is true ? "Remove" : "Add";

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}