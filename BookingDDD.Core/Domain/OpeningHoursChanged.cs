namespace BookingDDD.Core.Domain;

public sealed record OpeningHoursChanged(
    ResourceId ResourceId,
    int OpensAtHour,
    int ClosesAtHour) : IDomainEvent;
