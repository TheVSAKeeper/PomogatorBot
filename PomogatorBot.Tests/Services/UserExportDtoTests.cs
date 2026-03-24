using System.Text.Json;
using PomogatorBot.Web.Infrastructure.Entities;
using PomogatorBot.Web.Common.Subscriptions;
using PomogatorBot.Web.Services;

namespace PomogatorBot.Tests.Services;

[TestFixture]
public class UserExportDtoTests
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

        // Act
        var export = UserExportDto.FromUsers([user]);
        var json = JsonSerializer.Serialize(export, JsonOptions);
        var deserialized = JsonSerializer.Deserialize<UserExportDto>(json, JsonOptions);

        // Assert
        Assert.That(deserialized, Is.Not.Null);
        Assert.That(deserialized!.Version, Is.EqualTo(1));
        Assert.That(deserialized.Users, Has.Count.EqualTo(1));

        var restored = deserialized.ToUsers();
        var u = restored[0];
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
        var export = UserExportDto.FromUsers([user]);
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
        var export = UserExportDto.FromUsers([user]);
        var json = JsonSerializer.Serialize(export, JsonOptions);
        var deserialized = JsonSerializer.Deserialize<UserExportDto>(json, JsonOptions);
        var restored = deserialized!.ToUsers();

        // Assert
        using (Assert.EnterMultipleScope())
        {
            Assert.That(restored[0].LastName, Is.Null);
            Assert.That(restored[0].Alias, Is.Null);
            Assert.That(restored[0].Subscriptions, Is.EqualTo(Subscribes.None));
        }
    }
}
