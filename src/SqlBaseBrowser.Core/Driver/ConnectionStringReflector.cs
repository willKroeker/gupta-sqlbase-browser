using System;
using System.Globalization;
using System.Reflection;

namespace SqlBaseBrowser.Core.Driver;

/// <summary>
/// Befüllt den treibereigenen ConnectionStringBuilder per Reflection. So bleibt die
/// Schlüsselsyntax des Connection-Strings Sache des Treibers, ohne dass zur Kompilierzeit
/// eine Referenz auf ihn nötig ist.
/// </summary>
internal static class ConnectionStringReflector
{
    public static string Build(Type builderType, ConnectionSettings settings)
    {
        var builder = Activator.CreateInstance(builderType)
            ?? throw new InvalidOperationException($"{builderType.FullName} konnte nicht instanziiert werden.");

        Set(builder, "DataSource", settings.Host);
        Set(builder, "Port", settings.Port);
        Set(builder, "InitialCatalog", settings.Database);
        Set(builder, "User", settings.User);
        Set(builder, "Password", settings.Password);
        Set(builder, "AutoCommit", true);

        return (string?)GetProperty(builder.GetType(), "ConnectionString").GetValue(builder, null) ?? "";
    }

    private static void Set(object target, string name, object value)
    {
        var property = GetProperty(target.GetType(), name);
        var converted = Convert.ChangeType(value, property.PropertyType, CultureInfo.InvariantCulture);
        property.SetValue(target, converted, null);
    }

    private static PropertyInfo GetProperty(Type type, string name) =>
        type.GetProperty(name, BindingFlags.Public | BindingFlags.Instance)
        ?? throw new InvalidOperationException(
            $"Der Treiber-Typ {type.FullName} hat keine Eigenschaft '{name}'. Ist die Treiberversion kompatibel?");
}
