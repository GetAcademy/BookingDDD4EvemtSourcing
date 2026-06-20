using BookingDDD.Core.Application.Commands.BookResource;
using BookingDDD.Core.Application.Commands.CancelBooking;
using BookingDDD.Core.Application.Commands.CreateResource;
using BookingDDD.Core.Application.EventSourcing;
using BookingDDD.Core.Application.Projections;
using BookingDDD.Core.Application.Queries;
using BookingDDD.Core.Application.Queries.GetAvailableSlots;
using BookingDDD.Core.Application.Queries.GetBookingsForResource;
using BookingDDD.Core.Application.Queries.GetCalendarForDay;
using BookingDDD.Core.Domain;

namespace BookingDDD.Test;

public class CommandHandlerTests
{
    [Test]
    public async Task CreateResourceHandler_AppendsResourceCreated()
    {
        var eventStore = new FakeEventStore();
        var projection = new FakeProjection();
        var handler = new CreateResourceHandler(eventStore, projection);
        var resourceId = ResourceId.New();

        var result = await handler.HandleAsync(new CreateResourceCommand(
            resourceId,
            "Meeting room",
            8,
            16));

        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(eventStore.AppendedEvents.Single(),
                Is.TypeOf<ResourceCreated>());
            Assert.That(eventStore.LastExpectedVersion, Is.Zero);
            Assert.That(projection.Events.Single(),
                Is.TypeOf<ResourceCreated>());
        });
    }

    [Test]
    public async Task BookResourceHandler_AppendsBookingCreatedWhenBookingSucceeds()
    {
        var eventStore = new FakeEventStore();
        var projection = new FakeProjection();
        var resourceId = SeedResource(eventStore);
        var handler = new BookResourceHandler(eventStore, projection);

        var result = await handler.HandleAsync(new BookResourceCommand(
            resourceId,
            new DateTime(2026, 6, 15, 10, 0, 0),
            new DateTime(2026, 6, 15, 11, 0, 0)));

        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(eventStore.AppendedEvents.Single(),
                Is.TypeOf<BookingCreated>());
            Assert.That(eventStore.LastExpectedVersion, Is.EqualTo(1));
            Assert.That(projection.Events.Single(),
                Is.TypeOf<BookingCreated>());
        });
    }

    [Test]
    public async Task BookResourceHandler_DoesNotAppendWhenPeriodOverlaps()
    {
        var eventStore = new FakeEventStore();
        var projection = new FakeProjection();
        var resourceId = SeedResource(
            eventStore,
            new BookingCreated(
                BookingId.New(),
                ResourceId.New(),
                new DateTime(2026, 6, 15, 10, 0, 0),
                new DateTime(2026, 6, 15, 12, 0, 0)));
        var handler = new BookResourceHandler(eventStore, projection);

        var result = await handler.HandleAsync(new BookResourceCommand(
            resourceId,
            new DateTime(2026, 6, 15, 11, 0, 0),
            new DateTime(2026, 6, 15, 13, 0, 0)));

        Assert.Multiple(() =>
        {
            Assert.That(result.IsFailure, Is.True);
            Assert.That(result.ErrorMessage, Is.EqualTo(
                "Resource is not available for this period."));
            Assert.That(eventStore.AppendCount, Is.Zero);
            Assert.That(projection.ApplyCount, Is.Zero);
        });
    }

    [Test]
    public async Task BookResourceHandler_ReturnsFailureWhenResourceDoesNotExist()
    {
        var eventStore = new FakeEventStore();
        var projection = new FakeProjection();
        var handler = new BookResourceHandler(eventStore, projection);

        var result = await handler.HandleAsync(new BookResourceCommand(
            ResourceId.New(),
            new DateTime(2026, 6, 15, 10, 0, 0),
            new DateTime(2026, 6, 15, 11, 0, 0)));

        Assert.Multiple(() =>
        {
            Assert.That(result.ErrorMessage, Is.EqualTo(
                "Resource does not exist."));
            Assert.That(eventStore.AppendCount, Is.Zero);
            Assert.That(projection.ApplyCount, Is.Zero);
        });
    }

    [Test]
    public async Task CancelBookingHandler_AppendsBookingCancelled()
    {
        var eventStore = new FakeEventStore();
        var projection = new FakeProjection();
        var queries = new FakeBookingQueries();
        var bookingId = BookingId.New();
        var resourceId = SeedResource(
            eventStore,
            new BookingCreated(
                bookingId,
                ResourceId.New(),
                new DateTime(2026, 6, 15, 10, 0, 0),
                new DateTime(2026, 6, 15, 11, 0, 0)));
        queries.BookingOwners[bookingId] = resourceId;
        var handler = new CancelBookingHandler(
            eventStore,
            queries,
            projection);

        var result = await handler.HandleAsync(new CancelBookingCommand(
            bookingId,
            new DateTime(2026, 6, 15, 9, 0, 0)));

        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(eventStore.AppendedEvents.Single(),
                Is.TypeOf<BookingCancelled>());
            Assert.That(projection.Events.Single(),
                Is.TypeOf<BookingCancelled>());
        });
    }

    [Test]
    public async Task CancelBookingHandler_DoesNotAppendWhenBookingIsMissing()
    {
        var eventStore = new FakeEventStore();
        var projection = new FakeProjection();
        var queries = new FakeBookingQueries();
        var handler = new CancelBookingHandler(
            eventStore,
            queries,
            projection);

        var result = await handler.HandleAsync(new CancelBookingCommand(
            BookingId.New(),
            new DateTime(2026, 6, 15, 9, 0, 0)));

        Assert.Multiple(() =>
        {
            Assert.That(result.ErrorMessage, Is.EqualTo(
                "Booking does not exist."));
            Assert.That(eventStore.AppendCount, Is.Zero);
            Assert.That(projection.ApplyCount, Is.Zero);
        });
    }

    private static ResourceId SeedResource(
        FakeEventStore eventStore,
        params IDomainEvent[] events)
    {
        var resourceId = ResourceId.New();
        eventStore.Seed(
            resourceId.Value,
            new IDomainEvent[]
            {
                new ResourceCreated(
                    resourceId,
                    "Meeting room",
                    8,
                    16)
            }.Concat(events.Select(UpdateResourceId)));

        return resourceId;

        IDomainEvent UpdateResourceId(IDomainEvent domainEvent) =>
            domainEvent switch
            {
                BookingCreated bookingCreated => bookingCreated with
                {
                    ResourceId = resourceId
                },
                BookingCancelled bookingCancelled => bookingCancelled with
                {
                    ResourceId = resourceId
                },
                _ => domainEvent
            };
    }

    private sealed class FakeEventStore : IEventStore
    {
        private readonly Dictionary<Guid, List<IDomainEvent>> _streams = [];

        public int AppendCount { get; private set; }
        public int LastExpectedVersion { get; private set; }
        public IReadOnlyCollection<IDomainEvent> AppendedEvents
        {
            get;
            private set;
        } = Array.Empty<IDomainEvent>();

        public void Seed(Guid aggregateId, IEnumerable<IDomainEvent> events)
        {
            _streams[aggregateId] = events.ToList();
        }

        public Task<EventStream> LoadAsync(Guid aggregateId)
        {
            var events = _streams.TryGetValue(aggregateId, out var stream)
                ? stream.ToArray()
                : [];

            return Task.FromResult(new EventStream(
                aggregateId,
                events.Length,
                events));
        }

        public Task AppendAsync(
            Guid aggregateId,
            string aggregateType,
            int expectedVersion,
            IReadOnlyCollection<IDomainEvent> events)
        {
            if (!_streams.TryGetValue(aggregateId, out var stream))
            {
                stream = [];
                _streams[aggregateId] = stream;
            }

            if (stream.Count != expectedVersion)
            {
                throw new InvalidOperationException(
                    "The event stream has changed since it was loaded.");
            }

            AppendCount++;
            LastExpectedVersion = expectedVersion;
            AppendedEvents = events.ToArray();
            stream.AddRange(events);
            return Task.CompletedTask;
        }
    }

    private sealed class FakeProjection : IProjection
    {
        public int ApplyCount { get; private set; }
        public IReadOnlyCollection<IDomainEvent> Events { get; private set; } =
            Array.Empty<IDomainEvent>();

        public Task ApplyAsync(IReadOnlyCollection<IDomainEvent> events)
        {
            ApplyCount++;
            Events = events;
            return Task.CompletedTask;
        }
    }

    private sealed class FakeBookingQueries : IBookingQueries
    {
        public Dictionary<BookingId, ResourceId> BookingOwners { get; } = [];

        public Task<IReadOnlyCollection<BookingForResourceDto>>
            GetBookingsForResourceAsync(ResourceId resourceId) =>
            Task.FromResult<IReadOnlyCollection<BookingForResourceDto>>(
                Array.Empty<BookingForResourceDto>());

        public Task<IReadOnlyCollection<CalendarItemDto>>
            GetCalendarForDayAsync(DateOnly date) =>
            Task.FromResult<IReadOnlyCollection<CalendarItemDto>>(
                Array.Empty<CalendarItemDto>());

        public Task<IReadOnlyCollection<AvailableSlotDto>>
            GetAvailableSlotsAsync(ResourceId resourceId, DateOnly date) =>
            Task.FromResult<IReadOnlyCollection<AvailableSlotDto>>(
                Array.Empty<AvailableSlotDto>());

        public Task<ResourceId?> FindResourceIdForBookingAsync(
            BookingId bookingId) =>
            Task.FromResult(
                BookingOwners.TryGetValue(bookingId, out var resourceId)
                    ? resourceId
                    : (ResourceId?)null);
    }
}
