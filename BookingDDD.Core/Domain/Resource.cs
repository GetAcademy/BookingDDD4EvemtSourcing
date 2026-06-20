namespace BookingDDD.Core.Domain;

public sealed class Resource : AggregateRoot
{
    private readonly List<Booking> _bookings = [];
    private bool _exists;

    private Resource()
    {
    }

    public ResourceId Id { get; private set; }
    public string Name { get; private set; } = "";
    public OpeningHours OpeningHours { get; private set; } = null!;
    public IReadOnlyCollection<Booking> Bookings => _bookings.AsReadOnly();
    public bool Exists => _exists;

    public static Result<Resource> Create(
        ResourceId id,
        string name,
        OpeningHours openingHours)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return Result<Resource>.Fail("Resource name is required.");
        }

        var resource = new Resource();
        resource.RecordThat(new ResourceCreated(
            id,
            name,
            openingHours.OpensAtHour,
            openingHours.ClosesAtHour));

        return Result<Resource>.Success(resource);
    }

    public static Resource Rehydrate(IEnumerable<IDomainEvent> events)
    {
        var resource = new Resource();

        foreach (var @event in events)
        {
            resource.Apply(@event);
        }

        resource.ClearUncommittedEvents();
        return resource;
    }

    public Result<Booking> Book(BookingPeriod period)
    {
        if (!_exists)
        {
            return Result<Booking>.Fail("Resource does not exist.");
        }

        if (!period.IsIn(OpeningHours))
        {
            return Result<Booking>.Fail(
                "Booking must be within opening hours.");
        }

        if (_bookings.Any(booking =>
                booking.IsActive && booking.Overlaps(period)))
        {
            return Result<Booking>.Fail(
                "Resource is not available for this period.");
        }

        var bookingId = BookingId.New();
        RecordThat(new BookingCreated(
            bookingId,
            Id,
            period.Start,
            period.End));

        var booking = _bookings.Single(candidate =>
            candidate.Id == bookingId);

        return Result<Booking>.Success(booking);
    }

    public Result<Booking> CancelBooking(BookingId bookingId, DateTime now)
    {
        if (!_exists)
        {
            return Result<Booking>.Fail("Resource does not exist.");
        }

        var booking = _bookings.SingleOrDefault(candidate =>
            candidate.Id == bookingId);

        if (booking is null)
        {
            return Result<Booking>.Fail(
                "Booking does not exist on this resource.");
        }

        var result = booking.EnsureCanBeCancelled(now);
        if (result.IsFailure)
        {
            return result;
        }

        RecordThat(new BookingCancelled(
            booking.Id,
            Id,
            booking.Period.Start,
            booking.Period.End));

        return result;
    }

    public Result<Resource> ChangeOpeningHours(OpeningHours openingHours)
    {
        if (!_exists)
        {
            return Result<Resource>.Fail("Resource does not exist.");
        }

        var activeBookingOutsideOpeningHours = _bookings.Any(booking =>
            booking.IsActive && !booking.Period.IsIn(openingHours));

        if (activeBookingOutsideOpeningHours)
        {
            return Result<Resource>.Fail(
                "Opening hours cannot exclude active bookings.");
        }

        RecordThat(new OpeningHoursChanged(
            Id,
            openingHours.OpensAtHour,
            openingHours.ClosesAtHour));

        return Result<Resource>.Success(this);
    }

    private void RecordThat(IDomainEvent domainEvent)
    {
        Apply(domainEvent);
        AddUncommittedEvent(domainEvent);
    }

    private void Apply(IDomainEvent domainEvent)
    {
        switch (domainEvent)
        {
            case ResourceCreated resourceCreated:
                Apply(resourceCreated);
                break;

            case OpeningHoursChanged openingHoursChanged:
                Apply(openingHoursChanged);
                break;

            case BookingCreated bookingCreated:
                Apply(bookingCreated);
                break;

            case BookingCancelled bookingCancelled:
                Apply(bookingCancelled);
                break;
        }
    }

    private void Apply(ResourceCreated domainEvent)
    {
        Id = domainEvent.ResourceId;
        Name = domainEvent.Name;
        OpeningHours = new OpeningHours(
            domainEvent.OpensAtHour,
            domainEvent.ClosesAtHour);
        _exists = true;
    }

    private void Apply(OpeningHoursChanged domainEvent)
    {
        OpeningHours = new OpeningHours(
            domainEvent.OpensAtHour,
            domainEvent.ClosesAtHour);
    }

    private void Apply(BookingCreated domainEvent)
    {
        var periodResult = BookingPeriod.Create(
            domainEvent.Start,
            domainEvent.End);
        if (periodResult.IsFailure)
        {
            throw new InvalidOperationException(
                $"Stored booking event {domainEvent.BookingId.Value} " +
                $"contains an invalid period: {periodResult.ErrorMessage}");
        }

        _bookings.Add(Booking.Rehydrate(
            domainEvent.BookingId,
            periodResult.Value!,
            BookingStatus.Active));
    }

    private void Apply(BookingCancelled domainEvent)
    {
        var booking = _bookings.SingleOrDefault(candidate =>
            candidate.Id == domainEvent.BookingId);

        if (booking is null)
        {
            throw new InvalidOperationException(
                $"Stored cancellation event {domainEvent.BookingId.Value} " +
                "does not match an existing booking.");
        }

        booking.MarkCancelled();
    }
}
