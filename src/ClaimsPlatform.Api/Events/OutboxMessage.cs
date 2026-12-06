using System.Text.Json;

namespace ClaimsPlatform.Api.Events;

/// <summary>
/// A domain event staged in the same database transaction as the claim change.
/// The dispatcher publishes it and marks it. Delivery is at-least-once.
/// </summary>
public sealed class OutboxMessage
{
    public Guid Id { get; set; }
    public string Type { get; set; } = string.Empty;
    public string Payload { get; set; } = string.Empty;
    public DateTimeOffset OccurredAt { get; set; }
    public bool Published { get; set; }
    public DateTimeOffset? PublishedAt { get; set; }
    public int Attempts { get; set; }
    public string? LastError { get; set; }

    public static OutboxMessage Create(string type, object payload) => new()
    {
        Id = Guid.NewGuid(),
        Type = type,
        Payload = JsonSerializer.Serialize(payload, JsonSerializerOptions.Web),
        OccurredAt = DateTimeOffset.UtcNow
    };
}
