using System.Security.Claims;
using System.Text.Json;
using Asp.Versioning;
using GreenfieldCoreApi.ApiModels;
using GreenfieldCoreServices.Models.Outbox;
using GreenfieldCoreServices.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GreenfieldCoreApi.Controllers;

/// <summary>
/// An in-memory outbox clients poll for messages. Message types are {category}.{name}; publishing or taking a type needs the
/// role "Outbox.{category}" (or "Outbox" for every category). "Outbox.{category}.Write" only allows publishing, and
/// "Outbox.{category}.Read" only allows taking. "Outbox.*.Write" and "Outbox.*.Read" do the same for every category.
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/[controller]")]
public class OutboxController(IOutboxService outboxService) : ControllerBase
{
    private const int MaxTakeLimit = 500;

    /// <summary>
    /// Publish a message to the outbox.
    /// </summary>
    /// <param name="request">The message type and its content.</param>
    /// <returns>The published message.</returns>
    [HttpPost]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    [Produces(typeof(OutboxMessage))]
    public IActionResult Publish([FromBody] OutboxPublishRequest request)
    {
        if (!OutboxMessageType.TryGetCategory(request.Type, out var category))
            return Problem(statusCode: StatusCodes.Status400BadRequest, detail: $"Invalid message type \"{request.Type}\". Types must be {OutboxMessageType.FormatDescription}.");

        if (request.Data.ValueKind is JsonValueKind.Undefined or JsonValueKind.Null)
            return Problem(statusCode: StatusCodes.Status400BadRequest, detail: "Data must be provided.");

        if (!OutboxMessageType.CanAccess(GetRoles(), category, OutboxAccess.Write))
            return Problem(statusCode: StatusCodes.Status403Forbidden, detail: $"Publishing \"{request.Type}\" messages requires the role \"{OutboxMessageType.CategoryRole(category, OutboxAccess.Write)}\" or \"{OutboxMessageType.CategoryRole(category)}\".");

        var publishResult = outboxService.Publish(request.Type, request.Data);
        return publishResult.IsSuccessful
            ? Ok(publishResult.GetNonNullOrThrow())
            : Problem(statusCode: publishResult.GetStatusCodeInt(), detail: publishResult.ErrorMessage);
    }

    /// <summary>
    /// Take the oldest waiting messages. Taken messages are removed from the outbox, so each message is only returned once.
    /// </summary>
    /// <param name="request">The types to take (empty = every category the client may use) and the most messages to return.</param>
    /// <returns>The taken messages, oldest first. Empty if none are waiting.</returns>
    [HttpPost("take")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [Produces(typeof(List<OutboxMessage>))]
    public IActionResult Take([FromBody] OutboxTakeRequest request)
    {
        if (request.Limit is < 1 or > MaxTakeLimit)
            return Problem(statusCode: StatusCodes.Status400BadRequest, detail: $"Limit must be between 1 and {MaxTakeLimit}.");

        var roles = GetRoles();
        var types = request.Types ?? [];

        // check every requested type before taking anything, so asking for a forbidden type never removes messages
        foreach (var type in types)
        {
            if (!OutboxMessageType.TryGetCategory(type, out var category))
                return Problem(statusCode: StatusCodes.Status400BadRequest, detail: $"Invalid message type \"{type}\". Types must be {OutboxMessageType.FormatDescription}.");
            if (!OutboxMessageType.CanAccess(roles, category, OutboxAccess.Read))
                return Problem(statusCode: StatusCodes.Status403Forbidden, detail: $"Taking \"{type}\" messages requires the role \"{OutboxMessageType.CategoryRole(category, OutboxAccess.Read)}\" or \"{OutboxMessageType.CategoryRole(category)}\".");
        }

        Func<string, bool> typeFilter;
        if (types.Count > 0)
        {
            var wantedTypes = new HashSet<string>(types, StringComparer.OrdinalIgnoreCase);
            typeFilter = wantedTypes.Contains;
        }
        else
        {
            // no types given: everything in the categories this client may use
            typeFilter = type => OutboxMessageType.TryGetCategory(type, out var category) && OutboxMessageType.CanAccess(roles, category, OutboxAccess.Read);
        }

        return Ok(outboxService.Take(typeFilter, request.Limit));
    }

    private HashSet<string> GetRoles()
    {
        return User.FindAll(ClaimTypes.Role).Select(c => c.Value).ToHashSet(StringComparer.OrdinalIgnoreCase);
    }
}
