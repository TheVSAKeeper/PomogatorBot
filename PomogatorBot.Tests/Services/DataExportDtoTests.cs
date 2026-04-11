using System.Text.Json;
using PomogatorBot.Web.Infrastructure.Entities;
using PomogatorBot.Web.Common.Subscriptions;
using PomogatorBot.Web.Services;
namespace PomogatorBot.Tests.Services;

[TestFixture]
public class DataExportDtoTests
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        WriteIndented = true,
    };

    [Test]
    public void SerializeAndDeserializeRoundTripPreservesAllFields()
    {
        // Arrange
        var user = new PomogatorUser
        {
            UserId = 123456789,
            Username = "john_doe",
            FirstName = "John",
            LastName = "Doe",
            Alias = "Johnny",
            CreatedAt = new DateTime(2026, 1, 15, 10, 30, 0, DateTimeKind.Utc),
            Subscriptions = Subscribes.EducationStreams | Subscribes.GameStreams,
        };

        var broadcast = new BroadcastHistory
        {
            Id = 1,
            MessageText = "Hello!",
            StartedAt = new DateTime(2026, 2, 1, 12, 0, 0, DateTimeKind.Utc),
            CompletedAt = new DateTime(2026, 2, 1, 12, 5, 0, DateTimeKind.Utc),
            AdminUserId = 123456789,
            TotalRecipients = 10,
            SuccessfulDeliveries = 9,
            FailedDeliveries = 1,
            Status = BroadcastStatus.Completed,
            ErrorSummary = "1 error",
        };

        var client = new ExternalClientEntity
        {
            Id = Guid.Parse("01234567-89ab-cdef-0123-456789abcdef"),
            Name = "TestClient",
            IsEnabled = true,
            CreatedAtUtc = new DateTime(2026, 3, 1, 0, 0, 0, DateTimeKind.Utc),
            CreatedByAdminUserId = 123456789,
            UsageCount = 42,
            KeyHash = "abc123hash",
        };

        // Act
        var export = DataExportDto.FromData([user], [broadcast], [client]);
        var json = JsonSerializer.Serialize(export, JsonOptions);
        var deserialized = JsonSerializer.Deserialize<DataExportDto>(json, JsonOptions);

        // Assert
        Assert.That(deserialized, Is.Not.Null);
        Assert.That(deserialized!.Version, Is.EqualTo(2));

        var restoredUsers = deserialized.ToUsers();
        var u = restoredUsers[0];
        using (Assert.EnterMultipleScope())
        {
            Assert.That(u.UserId, Is.EqualTo(123456789));
            Assert.That(u.Username, Is.EqualTo("john_doe"));
            Assert.That(u.FirstName, Is.EqualTo("John"));
            Assert.That(u.LastName, Is.EqualTo("Doe"));
            Assert.That(u.Alias, Is.EqualTo("Johnny"));
            Assert.That(u.CreatedAt, Is.EqualTo(new DateTime(2026, 1, 15, 10, 30, 0, DateTimeKind.Utc)));
            Assert.That(u.Subscriptions, Is.EqualTo(Subscribes.EducationStreams | Subscribes.GameStreams));
        }

        var restoredBroadcasts = deserialized.ToBroadcasts();
        var b = restoredBroadcasts[0];
        using (Assert.EnterMultipleScope())
        {
            Assert.That(b.Id, Is.EqualTo(1));
            Assert.That(b.MessageText, Is.EqualTo("Hello!"));
            Assert.That(b.StartedAt, Is.EqualTo(new DateTime(2026, 2, 1, 12, 0, 0, DateTimeKind.Utc)));
            Assert.That(b.CompletedAt, Is.EqualTo(new DateTime(2026, 2, 1, 12, 5, 0, DateTimeKind.Utc)));
            Assert.That(b.AdminUserId, Is.EqualTo(123456789));
            Assert.That(b.TotalRecipients, Is.EqualTo(10));
            Assert.That(b.SuccessfulDeliveries, Is.EqualTo(9));
            Assert.That(b.FailedDeliveries, Is.EqualTo(1));
            Assert.That(b.Status, Is.EqualTo(BroadcastStatus.Completed));
            Assert.That(b.ErrorSummary, Is.EqualTo("1 error"));
        }

        var restoredClients = deserialized.ToExternalClients();
        var c = restoredClients[0];
        using (Assert.EnterMultipleScope())
        {
            Assert.That(c.Id, Is.EqualTo(Guid.Parse("01234567-89ab-cdef-0123-456789abcdef")));
            Assert.That(c.Name, Is.EqualTo("TestClient"));
            Assert.That(c.IsEnabled, Is.True);
            Assert.That(c.CreatedAtUtc, Is.EqualTo(new DateTime(2026, 3, 1, 0, 0, 0, DateTimeKind.Utc)));
            Assert.That(c.CreatedByAdminUserId, Is.EqualTo(123456789));
            Assert.That(c.UsageCount, Is.EqualTo(42));
            Assert.That(c.KeyHash, Is.EqualTo("abc123hash"));
        }
    }

    [Test]
    public void SerializeSubscriptionsAsReadableString()
    {
        // Arrange
        var user = new PomogatorUser
        {
            UserId = 1,
            Username = "test",
            FirstName = "Test",
            CreatedAt = DateTime.UtcNow,
            Subscriptions = Subscribes.EducationStreams | Subscribes.GameStreams,
        };

        // Act
        var export = DataExportDto.FromData([user], [], []);
        var json = JsonSerializer.Serialize(export, JsonOptions);

        // Assert
        Assert.That(json, Does.Contain("EducationStreams, GameStreams"));
    }

    [Test]
    public void DeserializeNullOptionalFieldsPreservesNulls()
    {
        // Arrange
        var user = new PomogatorUser
        {
            UserId = 1,
            Username = "test",
            FirstName = "Test",
            LastName = null,
            Alias = null,
            CreatedAt = DateTime.UtcNow,
            Subscriptions = Subscribes.None,
        };

        // Act
        var export = DataExportDto.FromData([user], [], []);
        var json = JsonSerializer.Serialize(export, JsonOptions);
        var deserialized = JsonSerializer.Deserialize<DataExportDto>(json, JsonOptions);
        var restored = deserialized!.ToUsers();

        // Assert
        using (Assert.EnterMultipleScope())
        {
            Assert.That(restored[0].LastName, Is.Null);
            Assert.That(restored[0].Alias, Is.Null);
            Assert.That(restored[0].Subscriptions, Is.EqualTo(Subscribes.None));
        }
    }

    [Test]
    public void DeserializeVersion1FormatReturnsEmptyCollections()
    {
        // Arrange
        const string Json =
            """
            {
                "exportedAt": "2026-03-24T12:00:00Z",
                "version": 1,
                "users": [
                    {
                        "userId": 123,
                        "username": "test",
                        "firstName": "Test",
                        "lastName": null,
                        "alias": null,
                        "createdAt": "2026-01-01T00:00:00Z",
                        "subscriptions": "EducationStreams"
                    }
                ]
            }
            """;

        // Act
        var dto = JsonSerializer.Deserialize<DataExportDto>(Json, JsonOptions);

        // Assert
        using (Assert.EnterMultipleScope())
        {
            Assert.That(dto, Is.Not.Null);
            Assert.That(dto!.Version, Is.EqualTo(1));
            Assert.That(dto.Users, Has.Count.EqualTo(1));
            Assert.That(dto.Broadcasts, Is.Null);
            Assert.That(dto.ExternalClients, Is.Null);
            Assert.That(dto.ToBroadcasts(), Is.Empty);
            Assert.That(dto.ToExternalClients(), Is.Empty);
        }
    }

    [Test]
    public void ToBroadcastsSkipsInvalidStatus()
    {
        // Arrange
        var dto = new DataExportDto(DateTime.UtcNow, 2, [],
        [
            new(1, "Valid", DateTime.UtcNow, null, null, 10, 10, 0, "Completed", null, null),
            new(2, "Invalid", DateTime.UtcNow, null, null, 5, 0, 0, "NonExistent", null, null),
        ], []);

        // Act
        var broadcasts = dto.ToBroadcasts();

        // Assert
        Assert.That(broadcasts, Has.Count.EqualTo(1));
        Assert.That(broadcasts[0].MessageText, Is.EqualTo("Valid"));
    }

    [Test]
    public void ToExternalClientsSkipsEmptyNameOrKeyHash()
    {
        // Arrange
        var dto = new DataExportDto(DateTime.UtcNow, 2, [], [],
        [
            new(Guid.NewGuid(), "Valid", true, DateTime.UtcNow, null, null, null, 0, "hash123"),
            new(Guid.NewGuid(), "", true, DateTime.UtcNow, null, null, null, 0, "hash456"),
            new(Guid.NewGuid(), "NoHash", true, DateTime.UtcNow, null, null, null, 0, ""),
        ]);

        // Act
        var clients = dto.ToExternalClients();

        // Assert
        Assert.That(clients, Has.Count.EqualTo(1));
        Assert.That(clients[0].Name, Is.EqualTo("Valid"));
    }
}
