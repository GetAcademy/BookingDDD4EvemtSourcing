using BookingDDD.Core.Domain;

namespace BookingDDD.Core.Application.Commands.ChangeOpeningHours;

public sealed record ChangeOpeningHoursCommand(
    ResourceId ResourceId,
    int OpensAtHour,
    int ClosesAtHour);
