using System;
using System.Globalization;

namespace SqlBaseBrowser.Core.Export;

/// <summary>Kulturunabhängige Textdarstellung von Datenbankwerten.</summary>
public static class ValueFormatter
{
    public static string Format(object? value) => value switch
    {
        null or DBNull => "",
        IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
        _ => value.ToString() ?? "",
    };
}
