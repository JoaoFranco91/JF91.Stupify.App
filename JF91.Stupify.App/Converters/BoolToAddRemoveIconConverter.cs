using System;
using System.Globalization;
using Avalonia.Data.Converters;

namespace JF91.Stupify.App.Converters;

public sealed class BoolToAddRemoveIconConverter : IValueConverter
{
    // Font Awesome glyphs (Solid):
    // Remove = minus-circle (F056)
    // Add    = plus-circle  (F055)
    private const string RemoveGlyph = "\uf068";
    private const string AddGlyph    = "\uf067";

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is true ? RemoveGlyph : AddGlyph;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}