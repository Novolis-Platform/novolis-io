namespace Novolis.IO.Mobile.Android;

/// <summary>Validates Android identifiers before they reach a remote shell.</summary>
public static class AndroidInputValidator
{
    private static readonly System.Text.RegularExpressions.Regex PackageNameRegex = new(
        "^[A-Za-z][A-Za-z0-9_]*(?:\\.[A-Za-z][A-Za-z0-9_]*)+$",
        System.Text.RegularExpressions.RegexOptions.CultureInvariant |
        System.Text.RegularExpressions.RegexOptions.Compiled);

    /// <summary>Returns whether a value is a valid Android application id.</summary>
    public static bool IsPackageName(string? value) =>
        !string.IsNullOrWhiteSpace(value) && PackageNameRegex.IsMatch(value.Trim());

    /// <summary>Throws when <paramref name="packageName"/> is not an application id.</summary>
    public static string RequirePackageName(string packageName)
    {
        if (!IsPackageName(packageName))
            throw new ArgumentException(
                $"Invalid Android package name '{packageName}'.",
                nameof(packageName));
        return packageName.Trim();
    }

    /// <summary>Throws when a property name contains shell metacharacters.</summary>
    public static string RequirePropertyName(string propertyName)
    {
        if (string.IsNullOrWhiteSpace(propertyName)
            || propertyName.Any(c => !(char.IsLetterOrDigit(c) || c is '.' or '_' or '-')))
        {
            throw new ArgumentException(
                $"Invalid Android property name '{propertyName}'.",
                nameof(propertyName));
        }

        return propertyName.Trim();
    }

    /// <summary>Quotes one argument for the Android shell.</summary>
    public static string QuoteShellArgument(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return "'" + value.Replace("'", "'\\''", StringComparison.Ordinal) + "'";
    }
}
