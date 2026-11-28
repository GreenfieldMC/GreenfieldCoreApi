namespace GreenfieldCoreServices.Models.Redblocks;

public class BulkGetRedblocksRequest
{
    /// <summary>
    /// The most keys one request can ask for.
    /// </summary>
    public const int MaxKeys = 100;

    /// <summary>
    /// The PROJECT-KEY of each redblock to get. The keys can be from different projects, and duplicates are ignored.
    /// </summary>
    public required List<string> Keys { get; set; } = [];
}

public class BulkGetRedblocksResult
{
    /// <summary>
    /// The redblocks that were found, in the order their keys were requested.
    /// </summary>
    public required List<Redblock> Redblocks { get; set; } = [];

    /// <summary>
    /// The requested keys with no redblock, either because the key is malformed, its project doesn't exist, or the
    /// project has no redblock with that key number.
    /// </summary>
    public required List<string> NotFound { get; set; } = [];
}
