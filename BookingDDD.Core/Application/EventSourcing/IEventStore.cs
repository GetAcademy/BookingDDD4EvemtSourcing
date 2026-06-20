using BookingDDD.Core.Domain;

namespace BookingDDD.Core.Application.EventSourcing;

public interface IEventStore
{
    Task<EventStream> LoadAsync(Guid aggregateId);

    Task AppendAsync(
        Guid aggregateId,
        string aggregateType,
        int expectedVersion,
        IReadOnlyCollection<IDomainEvent> events);
}
