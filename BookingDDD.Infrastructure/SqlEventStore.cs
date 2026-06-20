using BookingDDD.Core.Application.EventSourcing;
using BookingDDD.Core.Domain;
using Dapper;
using Microsoft.Data.SqlClient;

namespace BookingDDD.Infrastructure;

public sealed class SqlEventStore : IEventStore
{
    private readonly SqlServerOptions _options;

    public SqlEventStore(SqlServerOptions options)
    {
        _options = options;
    }

    public async Task<EventStream> LoadAsync(Guid aggregateId)
    {
        const string sql = """
            SELECT
                Id,
                AggregateId,
                AggregateType,
                Version,
                EventType,
                Payload,
                OccurredAtUtc
            FROM dbo.EventStore
            WHERE AggregateId = @AggregateId
            ORDER BY Version;
            """;

        await using var connection =
            new SqlConnection(_options.ConnectionString);
        await connection.OpenAsync();

        var storedEvents = (await connection.QueryAsync<StoredEvent>(
            sql,
            new { AggregateId = aggregateId })).AsList();

        var events = storedEvents
            .Select(storedEvent => EventSerializer.Deserialize(
                storedEvent.EventType,
                storedEvent.Payload))
            .ToArray();

        var version = storedEvents.Count == 0
            ? 0
            : storedEvents[^1].Version;

        return new EventStream(aggregateId, version, events);
    }

    public async Task AppendAsync(
        Guid aggregateId,
        string aggregateType,
        int expectedVersion,
        IReadOnlyCollection<IDomainEvent> events)
    {
        if (events.Count == 0)
        {
            return;
        }

        const string currentVersionSql = """
            SELECT COALESCE(MAX(Version), 0)
            FROM dbo.EventStore WITH (UPDLOCK, HOLDLOCK)
            WHERE AggregateId = @AggregateId;
            """;

        const string insertSql = """
            INSERT INTO dbo.EventStore
                (Id, AggregateId, AggregateType, Version, EventType,
                 Payload, OccurredAtUtc)
            VALUES
                (@Id, @AggregateId, @AggregateType, @Version, @EventType,
                 @Payload, @OccurredAtUtc);
            """;

        await using var connection =
            new SqlConnection(_options.ConnectionString);
        await connection.OpenAsync();
        await using var transaction =
            await connection.BeginTransactionAsync();

        var currentVersion = await connection.ExecuteScalarAsync<int>(
            currentVersionSql,
            new { AggregateId = aggregateId },
            transaction);

        if (currentVersion != expectedVersion)
        {
            await transaction.RollbackAsync();
            throw new InvalidOperationException(
                "The event stream has changed since it was loaded.");
        }

        var version = expectedVersion;
        foreach (var domainEvent in events)
        {
            version++;
            var serialized = EventSerializer.Serialize(domainEvent);

            await connection.ExecuteAsync(
                insertSql,
                new
                {
                    Id = Guid.NewGuid(),
                    AggregateId = aggregateId,
                    AggregateType = aggregateType,
                    Version = version,
                    serialized.EventType,
                    serialized.Payload,
                    OccurredAtUtc = DateTime.UtcNow
                },
                transaction);
        }

        await transaction.CommitAsync();
    }
}
