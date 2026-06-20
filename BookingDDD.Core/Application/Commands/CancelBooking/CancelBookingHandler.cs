using BookingDDD.Core.Application.EventSourcing;
using BookingDDD.Core.Application.Projections;
using BookingDDD.Core.Application.Queries;
using BookingDDD.Core.Domain;

namespace BookingDDD.Core.Application.Commands.CancelBooking;

public sealed class CancelBookingHandler
{
    private readonly IEventStore _eventStore;
    private readonly IBookingQueries _bookingQueries;
    private readonly IProjection _projection;

    public CancelBookingHandler(
        IEventStore eventStore,
        IBookingQueries bookingQueries,
        IProjection projection)
    {
        _eventStore = eventStore;
        _bookingQueries = bookingQueries;
        _projection = projection;
    }

    public async Task<Result<Booking>> HandleAsync(
        CancelBookingCommand command)
    {
        var resourceId =
            await _bookingQueries.FindResourceIdForBookingAsync(
                command.BookingId);
        if (resourceId is null)
        {
            return Result<Booking>.Fail("Booking does not exist.");
        }

        var stream = await _eventStore.LoadAsync(resourceId.Value.Value);
        var resource = Resource.Rehydrate(stream.Events);
        if (!resource.Exists)
        {
            return Result<Booking>.Fail("Resource does not exist.");
        }

        var result = resource.CancelBooking(
            command.BookingId,
            command.Now);
        if (result.IsFailure)
        {
            return result;
        }

        await AppendAndProjectAsync(resource, stream.Version);
        return result;
    }

    private async Task AppendAndProjectAsync(
        Resource resource,
        int expectedVersion)
    {
        var events = resource.UncommittedEvents.ToArray();

        await _eventStore.AppendAsync(
            resource.Id.Value,
            "Resource",
            expectedVersion,
            events);
        await _projection.ApplyAsync(events);
        resource.ClearUncommittedEvents();
    }
}
