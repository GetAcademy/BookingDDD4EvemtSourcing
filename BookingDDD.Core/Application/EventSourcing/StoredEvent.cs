namespace BookingDDD.Core.Application.EventSourcing;

public sealed record StoredEvent(
    Guid Id,
    Guid AggregateId,
    string AggregateType,
    int Version,
    string EventType,
    string Payload,
    DateTime OccurredAtUtc);
