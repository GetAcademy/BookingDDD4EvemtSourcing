using BookingDDD.Core.Application.EventSourcing;
using BookingDDD.Core.Domain;

namespace BookingDDD.Test;

public class EventSerializerTests
{
    [Test]
    public void Deserialize_ReadsSeededResourceCreatedPayload()
    {
        const string payload = """
            {
                "resourceId": {
                    "value": "00000000-0000-0000-0000-000000000000"
                },
                "name": "Meeting room A",
                "opensAtHour": 8,
                "closesAtHour": 16
            }
            """;

        var domainEvent = EventSerializer.Deserialize(
            nameof(ResourceCreated),
            payload);

        var resourceCreated = (ResourceCreated)domainEvent;

        Assert.Multiple(() =>
        {
            Assert.That(resourceCreated.ResourceId.Value,
                Is.EqualTo(Guid.Empty));
            Assert.That(resourceCreated.Name, Is.EqualTo("Meeting room A"));
            Assert.That(resourceCreated.OpensAtHour, Is.EqualTo(8));
            Assert.That(resourceCreated.ClosesAtHour, Is.EqualTo(16));
        });
    }
}
