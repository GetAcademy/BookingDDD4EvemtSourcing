using BookingDDD.Core.Domain;

namespace BookingDDD.Core.Application.EventSourcing;

public sealed record EventStream(
    Guid AggregateId,
    int Version,
    IReadOnlyCollection<IDomainEvent> Events);
