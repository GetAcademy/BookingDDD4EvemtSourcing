using BookingDDD.Core.Domain;

namespace BookingDDD.Test;

public class ResourceTests
{
    [Test]
    public void Rehydrate_BuildsCurrentStateFromEvents()
    {
        var resourceId = ResourceId.New();
        var bookingId = BookingId.New();

        var resource = Resource.Rehydrate(
        [
            new ResourceCreated(resourceId, "Meeting room", 8, 16),
            new BookingCreated(
                bookingId,
                resourceId,
                new DateTime(2026, 6, 15, 10, 0, 0),
                new DateTime(2026, 6, 15, 11, 0, 0)),
            new BookingCancelled(
                bookingId,
                resourceId,
                new DateTime(2026, 6, 15, 10, 0, 0),
                new DateTime(2026, 6, 15, 11, 0, 0)),
            new OpeningHoursChanged(resourceId, 9, 17)
        ]);

        Assert.Multiple(() =>
        {
            Assert.That(resource.Exists, Is.True);
            Assert.That(resource.Id, Is.EqualTo(resourceId));
            Assert.That(resource.OpeningHours.OpensAtHour, Is.EqualTo(9));
            Assert.That(resource.OpeningHours.ClosesAtHour, Is.EqualTo(17));
            Assert.That(resource.Bookings.Single().Status,
                Is.EqualTo(BookingStatus.Cancelled));
            Assert.That(resource.UncommittedEvents, Is.Empty);
        });
    }

    [Test]
    public void Book_RecordsBookingCreated()
    {
        var resource = CreateResource();
        var period = TestPeriods.Create(10, 11);

        var result = resource.Book(period);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(result.Value!.Status, Is.EqualTo(
                BookingStatus.Active));
            Assert.That(resource.Bookings, Has.Count.EqualTo(1));
            Assert.That(resource.UncommittedEvents.Single(),
                Is.TypeOf<BookingCreated>());
        });
    }

    [Test]
    public void Book_RejectsPeriodOutsideOpeningHours()
    {
        var resource = CreateResource();

        var result = resource.Book(TestPeriods.Create(18, 19));

        Assert.Multiple(() =>
        {
            Assert.That(result.IsFailure, Is.True);
            Assert.That(result.ErrorMessage, Is.EqualTo(
                "Booking must be within opening hours."));
            Assert.That(resource.Bookings, Is.Empty);
            Assert.That(resource.UncommittedEvents, Is.Empty);
        });
    }

    [Test]
    public void Book_RejectsOverlappingActiveBooking()
    {
        var resourceId = ResourceId.New();
        var resource = CreateResource(
            resourceId,
            new BookingCreated(
                BookingId.New(),
                resourceId,
                new DateTime(2026, 6, 15, 10, 0, 0),
                new DateTime(2026, 6, 15, 12, 0, 0)));

        var result = resource.Book(TestPeriods.Create(11, 13));

        Assert.Multiple(() =>
        {
            Assert.That(result.IsFailure, Is.True);
            Assert.That(result.ErrorMessage, Is.EqualTo(
                "Resource is not available for this period."));
            Assert.That(resource.Bookings, Has.Count.EqualTo(1));
            Assert.That(resource.UncommittedEvents, Is.Empty);
        });
    }

    [Test]
    public void Book_AllowsOverlapWithCancelledBooking()
    {
        var resourceId = ResourceId.New();
        var bookingId = BookingId.New();
        var resource = CreateResource(
            resourceId,
            new BookingCreated(
                bookingId,
                resourceId,
                new DateTime(2026, 6, 15, 10, 0, 0),
                new DateTime(2026, 6, 15, 12, 0, 0)),
            new BookingCancelled(
                bookingId,
                resourceId,
                new DateTime(2026, 6, 15, 10, 0, 0),
                new DateTime(2026, 6, 15, 12, 0, 0)));

        var result = resource.Book(TestPeriods.Create(11, 13));

        Assert.That(result.IsSuccess, Is.True);
    }

    [Test]
    public void CancelBooking_RecordsBookingCancelled()
    {
        var resourceId = ResourceId.New();
        var bookingId = BookingId.New();
        var resource = CreateResource(
            resourceId,
            new BookingCreated(
                bookingId,
                resourceId,
                new DateTime(2026, 6, 15, 10, 0, 0),
                new DateTime(2026, 6, 15, 11, 0, 0)));

        var result = resource.CancelBooking(
            bookingId,
            new DateTime(2026, 6, 15, 9, 0, 0));

        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(resource.Bookings.Single().Status,
                Is.EqualTo(BookingStatus.Cancelled));
            Assert.That(resource.UncommittedEvents.Single(),
                Is.TypeOf<BookingCancelled>());
        });
    }

    [Test]
    public void CancelBooking_RejectsCancellationAfterStart()
    {
        var resourceId = ResourceId.New();
        var bookingId = BookingId.New();
        var resource = CreateResource(
            resourceId,
            new BookingCreated(
                bookingId,
                resourceId,
                new DateTime(2026, 6, 15, 10, 0, 0),
                new DateTime(2026, 6, 15, 11, 0, 0)));

        var result = resource.CancelBooking(
            bookingId,
            new DateTime(2026, 6, 15, 10, 0, 0));

        Assert.Multiple(() =>
        {
            Assert.That(result.IsFailure, Is.True);
            Assert.That(resource.Bookings.Single().Status,
                Is.EqualTo(BookingStatus.Active));
            Assert.That(resource.UncommittedEvents, Is.Empty);
        });
    }

    private static Resource CreateResource(params IDomainEvent[] events) =>
        CreateResource(ResourceId.New(), events);

    private static Resource CreateResource(
        ResourceId resourceId,
        params IDomainEvent[] events) =>
        Resource.Rehydrate(
            new IDomainEvent[]
            {
                new ResourceCreated(
                    resourceId,
                    "Meeting room",
                    8,
                    16)
            }.Concat(events));
}
