using System;
using System.Globalization;
using Avalonia.Data.Converters;

namespace JF91.Stupify.App.Converters;

public sealed class CanManageToNewMemberLabelConverter : IValueConverter
{
    public static readonly CanManageToNewMemberLabelConverter Instance = new();

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var canManage = value is true;
        return canManage ? "Make Viewer" : "Make Manager";
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}