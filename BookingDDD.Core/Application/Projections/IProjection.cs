using BookingDDD.Core.Domain;

namespace BookingDDD.Core.Application.Projections;

public interface IProjection
{
    Task ApplyAsync(IReadOnlyCollection<IDomainEvent> events);
}
