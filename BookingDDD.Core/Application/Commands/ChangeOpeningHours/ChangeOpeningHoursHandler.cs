using BookingDDD.Core.Application.EventSourcing;
using BookingDDD.Core.Application.Projections;
using BookingDDD.Core.Domain;

namespace BookingDDD.Core.Application.Commands.ChangeOpeningHours;

public sealed class ChangeOpeningHoursHandler
{
    private readonly IEventStore _eventStore;
    private readonly IProjection _projection;

    public ChangeOpeningHoursHandler(
        IEventStore eventStore,
        IProjection projection)
    {
        _eventStore = eventStore;
        _projection = projection;
    }

    public async Task<Result<Resource>> HandleAsync(
        ChangeOpeningHoursCommand command)
    {
        var openingHoursResult = CreateOpeningHours(
            command.OpensAtHour,
            command.ClosesAtHour);
        if (openingHoursResult.IsFailure)
        {
            return Result<Resource>.Fail(openingHoursResult.ErrorMessage!);
        }

        var stream = await _eventStore.LoadAsync(command.ResourceId.Value);
        var resource = Resource.Rehydrate(stream.Events);
        if (!resource.Exists)
        {
            return Result<Resource>.Fail("Resource does not exist.");
        }

        var result = resource.ChangeOpeningHours(openingHoursResult.Value!);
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
