using System.Net;
using System.Text.Json;
using GreenfieldCoreDataAccess.Database.UnitOfWork;
using GreenfieldCoreServices.Models.Outbox;
using GreenfieldCoreServices.Services.Interfaces;
using Microsoft.Extensions.Logging;

namespace GreenfieldCoreServices.Services;

/// <inheritdoc />
public class OutboxService(ILogger<OutboxService> logger) : IOutboxService
{
    /// <summary>
    /// The most messages one category holds before publishing to it is refused. Refusing (instead of dropping old messages)
    /// lets the publisher find out that nothing is taking the category's messages.
    /// </summary>
    public const int MaxMessagesPerCategory = 1000;

    /// <summary>
    /// How long a message waits to be taken before it is dropped.
    /// </summary>
    public static readonly TimeSpan MessageLifetime = TimeSpan.FromMinutes(15);

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly Lock _lock = new();

    // keyed by category; each list is oldest first, since messages are only ever appended
    private readonly Dictionary<string, LinkedList<OutboxMessage>> _categories = new(StringComparer.OrdinalIgnoreCase);
    private long _lastId;

    /// <inheritdoc />
    public Result<OutboxMessage> Publish(string type, object data)
    {
        return Publish(type, JsonSerializer.SerializeToElement(data, JsonOptions));
    }

    /// <inheritdoc />
    public Result<OutboxMessage> Publish(string type, JsonElement data)
    {
        if (!OutboxMessageType.TryGetCategory(type, out var category))
            return Result<OutboxMessage>.Failure($"Invalid message type \"{type}\". Types must be {OutboxMessageType.FormatDescription}.");

        lock (_lock)
        {
            RemoveExpired(DateTime.UtcNow);

            if (!_categories.TryGetValue(category, out var messages))
                _categories[category] = messages = new LinkedList<OutboxMessage>();

            if (messages.Count >= MaxMessagesPerCategory)
            {
                logger.LogWarning("Outbox category {Category} is full ({Count} waiting); refused a {Type} message", category, messages.Count, type);
                return Result<OutboxMessage>.Failure(
                    $"The outbox for \"{category}\" is full ({messages.Count} waiting). Is anything taking \"{category}\" messages?",
                    HttpStatusCode.ServiceUnavailable);
            }

            var message = new OutboxMessage
            {
                Id = ++_lastId,
                Type = type,
                // the element may belong to a document that gets disposed after the request, so keep a copy
                Data = data.Clone(),
                CreatedOn = DateTime.UtcNow
            };
            messages.AddLast(message);
            return Result<OutboxMessage>.Success(message);
        }
    }

    /// <inheritdoc />
    public List<OutboxMessage> Take(Func<string, bool> typeFilter, int limit)
    {
        if (limit < 1) return [];

        lock (_lock)
        {
            RemoveExpired(DateTime.UtcNow);

            // the oldest matching messages across every category; ids increase, so ordering by id is ordering by age
            var taken = _categories.Values
                .SelectMany(EnumerateNodes)
                .Where(node => typeFilter(node.Value.Type))
                .OrderBy(node => node.Value.Id)
                .Take(limit)
                .ToList();

            foreach (var node in taken)
                node.List!.Remove(node);

            return taken.Select(node => node.Value).ToList();
        }
    }

    /// <summary>
    /// Drops messages that have waited longer than <see cref="MessageLifetime"/>. Must be called while holding the lock.
    /// </summary>
    private void RemoveExpired(DateTime now)
    {
        var cutoff = now - MessageLifetime;
        foreach (var (category, messages) in _categories)
        {
            var dropped = 0;
            while (messages.First is { } oldest && oldest.Value.CreatedOn < cutoff)
            {
                messages.RemoveFirst();
                dropped++;
            }

            if (dropped > 0)
                logger.LogDebug("Dropped {Count} expired outbox messages from category {Category}", dropped, category);
        }
    }

    private static IEnumerable<LinkedListNode<OutboxMessage>> EnumerateNodes(LinkedList<OutboxMessage> list)
    {
        for (var node = list.First; node is not null; node = node.Next)
            yield return node;
    }
}
