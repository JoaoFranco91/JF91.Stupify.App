using System;
using System.Globalization;
using Avalonia.Data;
using Avalonia.Data.Converters;

namespace JF91.Stupify.App.Converters;

public sealed class EnumEqualsConverter : IValueConverter
{
    public static readonly EnumEqualsConverter Instance = new();

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is null || parameter is null) return false;
        return value.Equals(parameter);
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        // When checked, set SelectedTab to the enum in ConverterParameter.
        if (value is true && parameter is not null)
            return parameter;

        // Ignore "unchecked" so you can’t clear the selection.
        return BindingOperations.DoNothing;
    }
}