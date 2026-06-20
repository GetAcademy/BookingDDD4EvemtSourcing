using BookingDDD.Core.Application.EventSourcing;
using BookingDDD.Core.Application.Projections;
using BookingDDD.Core.Domain;

namespace BookingDDD.Core.Application.Commands.CreateResource;

public sealed class CreateResourceHandler
{
    private readonly IEventStore _eventStore;
    private readonly IProjection _projection;

    public CreateResourceHandler(
        IEventStore eventStore,
        IProjection projection)
    {
        _eventStore = eventStore;
        _projection = projection;
    }

    public async Task<Result<Resource>> HandleAsync(
        CreateResourceCommand command)
    {
        var openingHoursResult = CreateOpeningHours(
            command.OpensAtHour,
            command.ClosesAtHour);
        if (openingHoursResult.IsFailure)
        {
            return Result<Resource>.Fail(openingHoursResult.ErrorMessage!);
        }

        var stream = await _eventStore.LoadAsync(command.ResourceId.Value);
        if (stream.Version > 0)
        {
            return Result<Resource>.Fail("Resource already exists.");
        }

        var result = Resource.Create(
            command.ResourceId,
            command.Name,
            openingHoursResult.Value!);
        if (result.IsFailure)
        {
            return result;
        }

        await AppendAndProjectAsync(result.Value!, stream.Version);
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

    private static Result<OpeningHours> CreateOpeningHours(
        int opensAtHour,
        int closesAtHour)
    {
        try
        {
            return Result<OpeningHours>.Success(
                new OpeningHours(opensAtHour, closesAtHour));
        }
        catch (Exception exception) when (
            exception is ArgumentException or ArgumentOutOfRangeException)
        {
            return Result<OpeningHours>.Fail(exception.Message);
        }
    }
}
