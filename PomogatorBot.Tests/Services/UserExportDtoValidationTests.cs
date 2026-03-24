using PomogatorBot.Web.Services;
using System.Text.Json;

namespace PomogatorBot.Tests.Services;

[TestFixture]
public class UserExportDtoValidationTests
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
    };

    [Test]
    public void DeserializeValidJsonReturnsDto()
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
        var dto = JsonSerializer.Deserialize<UserExportDto>(Json, JsonOptions);

        // Assert
        using (Assert.EnterMultipleScope())
        {
            Assert.That(dto, Is.Not.Null);
            Assert.That(dto!.Version, Is.EqualTo(1));
            Assert.That(dto.Users, Has.Count.EqualTo(1));
            Assert.That(dto.Users[0].Username, Is.EqualTo("test"));
        }
    }

    [Test]
    public void DeserializeInvalidJsonThrows()
    {
        // Arrange
        const string Json = "not a json";

        // Act & Assert
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<UserExportDto>(Json, JsonOptions));
    }

    [Test]
    public void ToUsersSkipsUsersWithEmptyUsername()
    {
        // Arrange
        var dto = new UserExportDto(DateTime.UtcNow, 1,
        [
            new(1, "valid", "Valid", null, null, DateTime.UtcNow, "None"),
            new(2, "", "Empty", null, null, DateTime.UtcNow, "None"),
            new(3, "  ", "Whitespace", null, null, DateTime.UtcNow, "None"),
        ]);

        // Act
        var users = dto.ToUsers();

        // Assert
        Assert.That(users, Has.Count.EqualTo(1));
        Assert.That(users[0].Username, Is.EqualTo("valid"));
    }

    [Test]
    public void ToUsersSkipsUsersWithInvalidSubscriptions()
    {
        // Arrange
        var dto = new UserExportDto(DateTime.UtcNow, 1,
        [
            new(1, "valid", "Valid", null, null, DateTime.UtcNow, "EducationStreams"),
            new(2, "invalid_sub", "Bad", null, null, DateTime.UtcNow, "NonExistentSubscription"),
        ]);

        // Act
        var users = dto.ToUsers();

        // Assert
        Assert.That(users, Has.Count.EqualTo(1));
        Assert.That(users[0].Username, Is.EqualTo("valid"));
    }

    [Test]
    public void ToUsersSkipsNumericSubscriptionStrings()
    {
        // Arrange
        var dto = new UserExportDto(DateTime.UtcNow, 1,
        [
            new(1, "valid", "Valid", null, null, DateTime.UtcNow, "EducationStreams"),
            new(2, "numeric", "Numeric", null, null, DateTime.UtcNow, "999"),
        ]);

        // Act
        var users = dto.ToUsers();

        // Assert
        Assert.That(users, Has.Count.EqualTo(1));
        Assert.That(users[0].Username, Is.EqualTo("valid"));
    }

    [Test]
    public void ToUsersCountsSkippedUsers()
    {
        // Arrange
        var dto = new UserExportDto(DateTime.UtcNow, 1,
        [
            new(1, "valid", "Valid", null, null, DateTime.UtcNow, "None"),
            new(2, "", "Empty", null, null, DateTime.UtcNow, "None"),
            new(3, "bad_sub", "Bad", null, null, DateTime.UtcNow, "FakeSubscription"),
        ]);

        // Act
        var users = dto.ToUsers();
        var skipped = dto.Users.Count - users.Count;

        // Assert
        using (Assert.EnterMultipleScope())
        {
            Assert.That(users, Has.Count.EqualTo(1));
            Assert.That(skipped, Is.EqualTo(2));
        }
    }
}
