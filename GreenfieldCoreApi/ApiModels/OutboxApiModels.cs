using System.Text.Json;

namespace GreenfieldCoreApi.ApiModels;

public class OutboxPublishRequest
{
    /// <summary>
    /// The message type, as {category}.{name}, e.g. "redblock.changed".
    /// </summary>
    public required string Type { get; set; }

    /// <summary>
    /// The message content. Any JSON value except null.
    /// </summary>
    public JsonElement Data { get; set; }
}

public class OutboxTakeRequest
{
    /// <summary>
    /// The message types to take. If empty, takes from every category the client is allowed to use.
    /// </summary>
    public List<string>? Types { get; set; }

    /// <summary>
    /// The most messages to return, 1 to 500.
    /// </summary>
    public int Limit { get; set; } = 100;
}
