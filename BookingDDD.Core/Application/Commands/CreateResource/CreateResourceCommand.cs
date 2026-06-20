using BookingDDD.Core.Domain;

namespace BookingDDD.Core.Application.Commands.CreateResource;

public sealed record CreateResourceCommand(
    ResourceId ResourceId,
    string Name,
    int OpensAtHour,
    int ClosesAtHour);
