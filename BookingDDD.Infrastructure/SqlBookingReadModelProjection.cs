using System.Data.Common;
using BookingDDD.Core.Application.Projections;
using BookingDDD.Core.Domain;
using Dapper;
using Microsoft.Data.SqlClient;

namespace BookingDDD.Infrastructure;

public sealed class SqlBookingReadModelProjection : IProjection
{
    private readonly SqlServerOptions _options;

    public SqlBookingReadModelProjection(SqlServerOptions options)
    {
        _options = options;
    }

    public async Task ApplyAsync(IReadOnlyCollection<IDomainEvent> events)
    {
        if (events.Count == 0)
        {
            return;
        }

        await using var connection =
            new SqlConnection(_options.ConnectionString);
        await connection.OpenAsync();
        await using var transaction =
            await connection.BeginTransactionAsync();

        foreach (var domainEvent in events)
        {
            switch (domainEvent)
            {
                case ResourceCreated resourceCreated:
                    await ApplyAsync(connection, transaction, resourceCreated);
                    break;

                case OpeningHoursChanged openingHoursChanged:
                    await ApplyAsync(
                        connection,
                        transaction,
                        openingHoursChanged);
                    break;

                case BookingCreated bookingCreated:
                    await ApplyAsync(connection, transaction, bookingCreated);
                    break;

                case BookingCancelled bookingCancelled:
                    await ApplyAsync(
                        connection,
                        transaction,
                        bookingCancelled);
                    break;
            }
        }

        await transaction.CommitAsync();
    }

    private static Task ApplyAsync(
        SqlConnection connection,
        DbTransaction transaction,
        ResourceCreated domainEvent)
    {
        const string sql = """
            UPDATE dbo.Resources
            SET Name = @Name,
                OpensAtHour = @OpensAtHour,
                ClosesAtHour = @ClosesAtHour
            WHERE Id = @ResourceId;

            IF @@ROWCOUNT = 0
            BEGIN
                INSERT INTO dbo.Resources
                    (Id, Name, OpensAtHour, ClosesAtHour)
                VALUES
                    (@ResourceId, @Name, @OpensAtHour, @ClosesAtHour);
            END;
            """;

        return connection.ExecuteAsync(
            sql,
            new
            {
                ResourceId = domainEvent.ResourceId.Value,
                domainEvent.Name,
                domainEvent.OpensAtHour,
                domainEvent.ClosesAtHour
            },
            transaction);
    }

    private static Task ApplyAsync(
        SqlConnection connection,
        DbTransaction transaction,
        OpeningHoursChanged domainEvent)
    {
        const string sql = """
            UPDATE dbo.Resources
            SET OpensAtHour = @OpensAtHour,
                ClosesAtHour = @ClosesAtHour
            WHERE Id = @ResourceId;
            """;

        return connection.ExecuteAsync(
            sql,
            new
            {
                ResourceId = domainEvent.ResourceId.Value,
                domainEvent.OpensAtHour,
                domainEvent.ClosesAtHour
            },
            transaction);
    }

    private static Task ApplyAsync(
        SqlConnection connection,
        DbTransaction transaction,
        BookingCreated domainEvent)
    {
        const string sql = """
            UPDATE dbo.Bookings
            SET ResourceId = @ResourceId,
                StartTime = @StartTime,
                EndTime = @EndTime,
                Status = @Status
            WHERE Id = @BookingId;

            IF @@ROWCOUNT = 0
            BEGIN
                INSERT INTO dbo.Bookings
                    (Id, ResourceId, StartTime, EndTime, Status)
                VALUES
                    (@BookingId, @ResourceId, @StartTime, @EndTime,
                     @Status);
            END;
            """;

        return connection.ExecuteAsync(
            sql,
            new
            {
                BookingId = domainEvent.BookingId.Value,
                ResourceId = domainEvent.ResourceId.Value,
                StartTime = domainEvent.Start,
                EndTime = domainEvent.End,
                Status = (byte)BookingStatus.Active
            },
            transaction);
    }

    private static Task ApplyAsync(
        SqlConnection connection,
        DbTransaction transaction,
        BookingCancelled domainEvent)
    {
        const string sql = """
            UPDATE dbo.Bookings
            SET Status = @Status
            WHERE Id = @BookingId;
            """;

        return connection.ExecuteAsync(
            sql,
            new
            {
                BookingId = domainEvent.BookingId.Value,
                Status = (byte)BookingStatus.Cancelled
            },
            transaction);
    }
}
