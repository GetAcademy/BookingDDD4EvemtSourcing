using System.Text.Json;
using BookingDDD.Core.Domain;

namespace BookingDDD.Core.Application.EventSourcing;

public static class EventSerializer
{
    private static readonly JsonSerializerOptions Options = new(
        JsonSerializerDefaults.Web);

    private static readonly IReadOnlyDictionary<string, Type> EventTypes =
        new Dictionary<string, Type>
        {
            [nameof(ResourceCreated)] = typeof(ResourceCreated),
            [nameof(OpeningHoursChanged)] = typeof(OpeningHoursChanged),
            [nameof(BookingCreated)] = typeof(BookingCreated),
            [nameof(BookingCancelled)] = typeof(BookingCancelled)
        };

    public static SerializedEvent Serialize(IDomainEvent domainEvent)
    {
        var eventType = domainEvent.GetType().Name;
        var payload = JsonSerializer.Serialize(
            domainEvent,
            domainEvent.GetType(),
            Options);

        return new SerializedEvent(eventType, payload);
    }

    public static IDomainEvent Deserialize(string eventType, string payload)
    {
        if (!EventTypes.TryGetValue(eventType, out var type))
        {
            throw new InvalidOperationException(
                $"Unknown event type '{eventType}'.");
        }

        var domainEvent = JsonSerializer.Deserialize(payload, type, Options);

        return domainEvent is IDomainEvent typedDomainEvent
            ? typedDomainEvent
            : throw new InvalidOperationException(
                $"Payload for '{eventType}' was not a domain event.");
    }
}

public sealed record SerializedEvent(
    string EventType,
    string Payload);
