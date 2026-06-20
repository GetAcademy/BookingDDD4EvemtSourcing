namespace BookingDDD.Core.Domain;

public sealed record ResourceCreated(
    ResourceId ResourceId,
    string Name,
    int OpensAtHour,
    int ClosesAtHour) : IDomainEvent;
