using System;
using System.Collections.Generic;
using System.Globalization;
using Avalonia.Data.Converters;

namespace JF91.Stupify.App.Converters;

public sealed class MemberRoleBadgeConverter : IMultiValueConverter
{
    public static readonly MemberRoleBadgeConverter Instance = new();

    public object? Convert
    (
        IList<object?> values,
        Type targetType,
        object? parameter,
        CultureInfo culture
    )
    {
        // values[0] = IsOwner (bool)
        // values[1] = CanManage (bool)
        var isOwner = values.Count > 0 && values[0] is true;
        if (isOwner) return "Owner";

        var canManage = values.Count > 1 && values[1] is true;
        return canManage ? "Manager" : "Viewer";
    }
}