namespace BookingDDD.Core.Domain;

public abstract class AggregateRoot
{
    private readonly List<IDomainEvent> _uncommittedEvents = [];

    public IReadOnlyCollection<IDomainEvent> UncommittedEvents =>
        _uncommittedEvents.AsReadOnly();

    public IReadOnlyCollection<IDomainEvent> DomainEvents =>
        UncommittedEvents;

    protected void AddUncommittedEvent(IDomainEvent domainEvent)
    {
        _uncommittedEvents.Add(domainEvent);
    }

    public void ClearUncommittedEvents()
    {
        _uncommittedEvents.Clear();
    }

    public void ClearDomainEvents() => ClearUncommittedEvents();
}
