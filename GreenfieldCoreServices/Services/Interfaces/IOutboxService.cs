using System.Text.Json;
using GreenfieldCoreDataAccess.Database.UnitOfWork;
using GreenfieldCoreServices.Models.Outbox;

namespace GreenfieldCoreServices.Services.Interfaces;

/// <summary>
/// An in-memory outbox: the api publishes messages, clients (e.g. the discord bot) take them by polling.
/// Messages are not persisted; they are lost on restart and expire after a while. Permissions are not checked here.
/// </summary>
public interface IOutboxService
{
    /// <summary>
    /// Adds a message to the outbox.
    /// </summary>
    /// <param name="type">The message type, {category}.{name}.</param>
    /// <param name="data">The message content.</param>
    /// <returns>The published message; a 400 failure if the type is malformed, or 503 if the type's category is full.</returns>
    Result<OutboxMessage> Publish(string type, JsonElement data);

    /// <summary>
    /// Adds a message to the outbox, serialising the data as JSON (camelCase).
    /// </summary>
    /// <inheritdoc cref="Publish(string, JsonElement)"/>
    Result<OutboxMessage> Publish(string type, object data);

    /// <summary>
    /// Removes and returns up to <paramref name="limit"/> of the oldest messages whose type matches. Each message is only ever returned once.
    /// </summary>
    /// <param name="typeFilter">Which message types to take; called with each waiting message's type.</param>
    /// <param name="limit">The most messages to return.</param>
    List<OutboxMessage> Take(Func<string, bool> typeFilter, int limit);
}
