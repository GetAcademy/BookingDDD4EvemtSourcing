# CQRS with Event Sourcing

This project is a teaching example of CQRS with Event Sourcing in a small
monolith.

## Command Side

Commands change the system. They live under
`BookingDDD.Core/Application/Commands`.

The commands in this version are:

- `CreateResource`
- `ChangeOpeningHours`
- `BookResource`
- `CancelBooking`

Command handlers do not load `Resource` from `Resources` and `Bookings`
tables anymore. They load events from `IEventStore`, replay those events into
the `Resource` aggregate, call a domain method, append new events, and update
the projection.

```text
Command
Command handler
Load event stream
Replay Resource aggregate
Call domain method
Append new events
Update projection/read model
Return result
```

## Event Store

The `EventStore` table is the source of truth for the write model. Each row is
a stored event with:

- aggregate id
- aggregate type
- version
- event type
- JSON payload
- occurred-at timestamp

`SqlEventStore` uses `expectedVersion` to show the basic idea of optimistic
concurrency. If the stream version has changed since it was loaded, append
fails.

## Replay

Replay means rebuilding current aggregate state from past events.

`Resource.Rehydrate(events)` starts with an empty `Resource` and applies each
event in order:

- `ResourceCreated` sets id, name, and opening hours.
- `OpeningHoursChanged` changes opening hours.
- `BookingCreated` adds an active booking.
- `BookingCancelled` marks a booking as cancelled.

The important distinction is:

```text
Command methods decide whether something is allowed.
Apply methods update state from something that already happened.
```

## Query Side

Queries only read data. They live under
`BookingDDD.Core/Application/Queries`.

The queries are:

- `GetBookingsForResource`
- `GetCalendarForDay`
- `GetAvailableSlots`

Queries read read model tables through `DapperBookingQueries`. They do not
replay the event stream for every request, and they do not call domain methods.

## Projections And Read Models

`SqlBookingReadModelProjection` updates read models after new events are
appended.

In this teaching version, the old `Resources` and `Bookings` tables are used
as read models:

- `ResourceCreated` inserts or updates `Resources`.
- `OpeningHoursChanged` updates opening hours in `Resources`.
- `BookingCreated` inserts or updates `Bookings`.
- `BookingCancelled` changes booking status to `Cancelled`.

The projection is updated synchronously after append so the flow is easy to
follow. In a larger system, projections are often updated asynchronously, which
introduces eventual consistency.

## CQRS Without Vs With Event Sourcing

CQRS without Event Sourcing:

- Commands use the domain model.
- State is stored in ordinary current-state tables.
- Queries read DTOs/read models.

CQRS with Event Sourcing:

- Commands use the domain model rebuilt from events.
- Events are the source of truth for the write model.
- Queries read projections/read models.

## Why This Is More Complex

Event Sourcing adds concepts that ordinary CQRS does not need:

- event store
- event serialization
- stream versioning
- replay
- projections
- handling projection lag in larger systems

That complexity can be useful when history and auditability matter. For this
booking example, it mainly exists to make the pattern visible and teachable.
