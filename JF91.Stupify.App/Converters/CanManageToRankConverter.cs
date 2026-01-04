using System;
using System.Globalization;
using Avalonia.Data.Converters;

namespace JF91.Stupify.App.Converters;

public sealed class CanManageToRankConverter : IValueConverter
{
    public static readonly CanManageToRankConverter Instance = new();

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var canManage = value is bool b && b;
        return canManage ? "Manager" : "Viewer";
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}