using System.Diagnostics.CodeAnalysis;
using System.Text.RegularExpressions;

namespace GreenfieldCoreServices.Models.Outbox;

/// <summary>
/// Outbox message types are {category}.{name}, e.g. "redblock.changed". A client needs the role "Outbox.{category}"
/// (or "Outbox" for every category) to publish or take messages of a type.
/// </summary>
public static partial class OutboxMessageType
{
    /// <summary>
    /// The role that allows publishing and taking messages of every category.
    /// </summary>
    public const string AllCategoriesRole = "Outbox";

    [GeneratedRegex("^([A-Za-z0-9_-]{1,32})\\.([A-Za-z0-9_-]{1,32})$")]
    private static partial Regex TypePattern();

    /// <summary>
    /// Checks the type's format and gets its category.
    /// </summary>
    /// <returns>False if the type isn't {category}.{name}.</returns>
    public static bool TryGetCategory(string? type, [NotNullWhen(true)] out string? category)
    {
        category = null;
        if (type is null) return false;

        var match = TypePattern().Match(type);
        if (!match.Success) return false;

        category = match.Groups[1].Value;
        return true;
    }

    /// <summary>
    /// The role a client needs to publish or take messages of the given category, besides <see cref="AllCategoriesRole"/>.
    /// </summary>
    public static string RequiredRole(string category) => $"{AllCategoriesRole}.{category}";

    /// <summary>
    /// The format types must follow, for error messages.
    /// </summary>
    public const string FormatDescription = "{category}.{name}, each part 1-32 letters, digits, '_' or '-'";
}
