using BookingDDD.Core.Application.Projections;
using BookingDDD.Core.Application.Queries.GetCalendarForDay;
using BookingDDD.Core.Domain;

namespace BookingDDD.Test;

public class ProjectionTests
{
    [Test]
    public async Task Projection_AddsReadModelWhenBookingCreatedIsApplied()
    {
        var projection = new InMemoryBookingReadModelProjection();
        var resourceId = ResourceId.New();
        var bookingId = BookingId.New();

        await projection.ApplyAsync(
        [
            new ResourceCreated(resourceId, "Meeting room", 8, 16),
            new BookingCreated(
                bookingId,
                resourceId,
                new DateTime(2026, 6, 15, 10, 0, 0),
                new DateTime(2026, 6, 15, 11, 0, 0))
        ]);

        var item = projection.CalendarItems.Single();

        Assert.Multiple(() =>
        {
            Assert.That(item.BookingId, Is.EqualTo(bookingId.Value));
            Assert.That(item.ResourceId, Is.EqualTo(resourceId.Value));
            Assert.That(item.ResourceName, Is.EqualTo("Meeting room"));
            Assert.That(item.Status, Is.EqualTo("Active"));
        });
    }

    private sealed class InMemoryBookingReadModelProjection : IProjection
    {
        private readonly Dictionary<ResourceId, string> _resourceNames = [];
        private readonly Dictionary<BookingId, CalendarItemDto> _bookings = [];

        public IReadOnlyCollection<CalendarItemDto> CalendarItems =>
            _bookings.Values.ToArray();

        public Task ApplyAsync(IReadOnlyCollection<IDomainEvent> events)
        {
            foreach (var domainEvent in events)
            {
                switch (domainEvent)
                {
                    case ResourceCreated resourceCreated:
                        _resourceNames[resourceCreated.ResourceId] =
                            resourceCreated.Name;
                        break;

                    case BookingCreated bookingCreated:
                        _bookings[bookingCreated.BookingId] =
                            new CalendarItemDto(
                                bookingCreated.BookingId.Value,
                                bookingCreated.ResourceId.Value,
                                _resourceNames[bookingCreated.ResourceId],
                                bookingCreated.Start,
                                bookingCreated.End,
                                BookingStatus.Active.ToString());
                        break;

                    case BookingCancelled bookingCancelled:
                        var current = _bookings[bookingCancelled.BookingId];
                        _bookings[bookingCancelled.BookingId] =
                            current with
                            {
                                Status = BookingStatus.Cancelled.ToString()
                            };
                        break;
                }
            }

            return Task.CompletedTask;
        }
    }
}
