using System.Text.Json;

namespace GreenfieldCoreServices.Models.Outbox;

/// <summary>
/// A message waiting in the outbox for a client to take it.
/// </summary>
public class OutboxMessage
{
    /// <summary>
    /// Increases with every message published, so messages can be ordered and told apart in logs.
    /// </summary>
    public required long Id { get; init; }

    /// <summary>
    /// The message type, as {category}.{name}, e.g. "redblock.changed". The category decides which clients may publish and take it.
    /// </summary>
    public required string Type { get; init; }

    /// <summary>
    /// The message content. Its shape depends on the type.
    /// </summary>
    public required JsonElement Data { get; init; }

    /// <summary>
    /// When the message was published (UTC).
    /// </summary>
    public required DateTime CreatedOn { get; init; }
}
