# BookingDDD

This repository is a teaching example of CQRS with Event Sourcing in a small
C# / ASP.NET Minimal API application for booking resources.

It demonstrates:

- `Resource` as an event-sourced aggregate root
- commands that load events, replay the aggregate, and append new events
- an `EventStore` table as the source of truth for the write model
- projections that update read model tables after events are appended
- query handlers that read DTOs/read models, not aggregates
- a small HTTP API and browser-console example

See `docs/cqrs-with-event-sourcing.md` for the teaching notes.

## Run

1. Run `database/create-database.sql` against a local SQL Server.
2. Adjust `BookingDDD.Api/appsettings.json` if needed.
3. Start the API:

   ```powershell
   dotnet run --project BookingDDD.Api
   ```

4. Open `http://localhost:5080`, then use the examples in the browser
   console.

The SQL script seeds a `ResourceCreated` event for resource
`00000000-0000-0000-0000-000000000000`, open from 08:00 to 16:00, and also
creates the matching read model row.

## Command Flow

```text
BookResource command
Load events
Replay Resource
resource.Book(period)
Append BookingCreated
Update read model projection
Query reads CalendarItemDto
```

## API Shape

Commands:

- `POST /api/resources`
- `POST /api/resources/{resourceId}/opening-hours`
- `POST /api/resources/{resourceId}/bookings`
- `POST /api/bookings/{bookingId}/cancel`

Queries:

- `GET /api/resources/{resourceId}/bookings`
- `GET /api/calendar?date=2026-06-15`
- `GET /api/resources/{resourceId}/available-slots?date=2026-06-15`

## Storage

`EventStore` is the write model source of truth.

`Resources` and `Bookings` are read model tables in this version. They are
updated by projections and used by query handlers.

There is no message bus, outbox, snapshotting, or microservice split in this
example. The point is to make the core Event Sourcing flow visible.
