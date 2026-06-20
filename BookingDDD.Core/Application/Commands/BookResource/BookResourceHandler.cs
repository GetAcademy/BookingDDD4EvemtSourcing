using BookingDDD.Core.Application.EventSourcing;
using BookingDDD.Core.Application.Projections;
using BookingDDD.Core.Domain;

namespace BookingDDD.Core.Application.Commands.BookResource;

public sealed class BookResourceHandler
{
    private readonly IEventStore _eventStore;
    private readonly IProjection _projection;

    public BookResourceHandler(
        IEventStore eventStore,
        IProjection projection)
    {
        _eventStore = eventStore;
        _projection = projection;
    }

    public async Task<Result<Booking>> HandleAsync(
        BookResourceCommand command)
    {
        var periodResult = BookingPeriod.Create(
            command.Start,
            command.End);
        if (periodResult.IsFailure)
        {
            return Result<Booking>.Fail(periodResult.ErrorMessage!);
        }

        var stream = await _eventStore.LoadAsync(command.ResourceId.Value);
        var resource = Resource.Rehydrate(stream.Events);
        if (!resource.Exists)
        {
            return Result<Booking>.Fail("Resource does not exist.");
        }

        var result = resource.Book(periodResult.Value!);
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
