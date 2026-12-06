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
    /// The role that allows publishing and taking messages of the given category.
    /// </summary>
    public static string CategoryRole(string category) => $"{AllCategoriesRole}.{category}";

    /// <summary>
    /// The narrowest role that allows the given access to the category, e.g. "Outbox.Redblock.Read".
    /// </summary>
    public static string CategoryRole(string category, OutboxAccess access) => $"{CategoryRole(category)}.{access}";

    /// <summary>
    /// Whether the roles allow the access to the category: "Outbox", "Outbox.*.{Read|Write}" (every category),
    /// "Outbox.{category}" or "Outbox.{category}.{Read|Write}". Roles must be compared ignoring case.
    /// </summary>
    public static bool CanAccess(IReadOnlySet<string> roles, string category, OutboxAccess access)
    {
        return roles.Contains(AllCategoriesRole)
               || roles.Contains(CategoryRole("*", access))
               || roles.Contains(CategoryRole(category))
               || roles.Contains(CategoryRole(category, access));
    }

    /// <summary>
    /// The format types must follow, for error messages.
    /// </summary>
    public const string FormatDescription = "{category}.{name}, each part 1-32 letters, digits, '_' or '-'";
}

/// <summary>
/// What a client wants to do with an outbox category. The names are used in role names, e.g. "Outbox.Redblock.Write".
/// </summary>
public enum OutboxAccess
{
    /// <summary>Take messages.</summary>
    Read,
    /// <summary>Publish messages.</summary>
    Write
}
