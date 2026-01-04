using System;
using System.Collections.Generic;
using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media;

namespace JF91.Stupify.App.Converters;

public sealed class MemberRoleBadgeBrushConverter : IMultiValueConverter
{
    public static readonly MemberRoleBadgeBrushConverter Instance = new();

    public object? Convert
    (
        IList<object?> values,
        Type targetType,
        object? parameter,
        CultureInfo culture
    )
    {
        var isOwner = values.Count > 0 && values[0] is true;
        var canManage = values.Count > 1 && values[1] is true;

        // Pick your opacity here (AA = ~67%).
        // Owner: Purple
        if (isOwner) return Brush.Parse("#6E76389B");   // purple w/ opacity

        // Manager: Gold
        if (canManage) return Brush.Parse("#AAD4AF37"); // gold w/ opacity

        // Viewer: dark
        return Brush.Parse("#AA222222");                // dark w/ opacity
    }
}