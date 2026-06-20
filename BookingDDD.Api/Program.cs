using BookingDDD.Api;
using BookingDDD.Core.Application.Commands.ChangeOpeningHours;
using BookingDDD.Core.Application.Commands.BookResource;
using BookingDDD.Core.Application.Commands.CancelBooking;
using BookingDDD.Core.Application.Commands.CreateResource;
using BookingDDD.Core.Application.EventSourcing;
using BookingDDD.Core.Application.Projections;
using BookingDDD.Core.Application.Queries;
using BookingDDD.Core.Application.Queries.GetAvailableSlots;
using BookingDDD.Core.Application.Queries.GetBookingsForResource;
using BookingDDD.Core.Application.Queries.GetCalendarForDay;
using BookingDDD.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("BookingDb")
    ?? throw new InvalidOperationException(
        "Connection string 'BookingDb' is missing.");

builder.Services.AddSingleton(new SqlServerOptions(connectionString));
builder.Services.AddSingleton(TimeProvider.System);

builder.Services.AddScoped<IEventStore, SqlEventStore>();
builder.Services.AddScoped<IProjection, SqlBookingReadModelProjection>();

builder.Services.AddScoped<CreateResourceHandler>();
builder.Services.AddScoped<ChangeOpeningHoursHandler>();
builder.Services.AddScoped<BookResourceHandler>();
builder.Services.AddScoped<CancelBookingHandler>();

builder.Services.AddScoped<IBookingQueries, DapperBookingQueries>();
builder.Services.AddScoped<GetBookingsForResourceHandler>();
builder.Services.AddScoped<GetCalendarForDayHandler>();
builder.Services.AddScoped<GetAvailableSlotsHandler>();

var app = builder.Build();

app.UseDefaultFiles();
app.UseStaticFiles();

app.MapPost(
    "/api/resources",
    BookingEndpoints.CreateResourceAsync);

app.MapPost(
    "/api/resources/{resourceId:guid}/opening-hours",
    BookingEndpoints.ChangeOpeningHoursAsync);

app.MapPost(
    "/api/resources/{resourceId:guid}/bookings",
    BookingEndpoints.CreateBookingAsync);

app.MapPost(
    "/api/bookings/{bookingId:guid}/cancel",
    BookingEndpoints.CancelBookingAsync);

app.MapGet(
    "/api/resources/{resourceId:guid}/bookings",
    BookingEndpoints.GetBookingsForResourceAsync);

app.MapGet(
    "/api/calendar",
    BookingEndpoints.GetCalendarForDayAsync);

app.MapGet(
    "/api/resources/{resourceId:guid}/available-slots",
    BookingEndpoints.GetAvailableSlotsAsync);

app.Run();

public partial class Program;
