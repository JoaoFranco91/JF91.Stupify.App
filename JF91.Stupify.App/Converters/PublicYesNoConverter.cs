using System;
using System.Globalization;
using Avalonia.Data.Converters;

namespace JF91.Stupify.App.Converters;

public sealed class PublicYesNoConverter : IValueConverter
{
    public static readonly PublicYesNoConverter Instance = new();

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var isPublic = value is true;
        return isPublic ? "Public: Yes" : "Public: No";
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}