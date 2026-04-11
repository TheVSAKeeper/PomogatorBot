using PomogatorBot.Web.Services;
using System.Text.Json;

namespace PomogatorBot.Tests.Services;

[TestFixture]
public class DataExportDtoValidationTests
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
                "version": 2,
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
                ],
                "broadcasts": [
                    {
                        "id": 1,
                        "messageText": "Hello",
                        "startedAt": "2026-02-01T12:00:00Z",
                        "completedAt": "2026-02-01T12:05:00Z",
                        "adminUserId": 123,
                        "totalRecipients": 10,
                        "successfulDeliveries": 10,
                        "failedDeliveries": 0,
                        "status": "Completed",
                        "errorSummary": null,
                        "messageEntities": null
                    }
                ],
                "externalClients": [
                    {
                        "id": "01234567-89ab-cdef-0123-456789abcdef",
                        "name": "TestClient",
                        "isEnabled": true,
                        "createdAtUtc": "2026-03-01T00:00:00Z",
                        "createdByAdminUserId": 123,
                        "revokedAtUtc": null,
                        "lastUsedAtUtc": null,
                        "usageCount": 0,
                        "keyHash": "abc123"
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
            Assert.That(dto!.Version, Is.EqualTo(2));
            Assert.That(dto.Users, Has.Count.EqualTo(1));
            Assert.That(dto.Users[0].Username, Is.EqualTo("test"));
            Assert.That(dto.Broadcasts, Has.Count.EqualTo(1));
            Assert.That(dto.Broadcasts![0].MessageText, Is.EqualTo("Hello"));
            Assert.That(dto.ExternalClients, Has.Count.EqualTo(1));
            Assert.That(dto.ExternalClients![0].Name, Is.EqualTo("TestClient"));
        }
    }

    [Test]
    public void DeserializeInvalidJsonThrows()
    {
        // Arrange
        const string Json = "not a json";

        // Act & Assert
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<DataExportDto>(Json, JsonOptions));
    }

    [Test]
    public void ToUsersSkipsUsersWithEmptyUsername()
    {
        // Arrange
        var dto = new DataExportDto(DateTime.UtcNow, 2,
        [
            new(1, "valid", "Valid", null, null, DateTime.UtcNow, "None"),
            new(2, "", "Empty", null, null, DateTime.UtcNow, "None"),
            new(3, "  ", "Whitespace", null, null, DateTime.UtcNow, "None"),
        ], [], []);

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
        var dto = new DataExportDto(DateTime.UtcNow, 2,
        [
            new(1, "valid", "Valid", null, null, DateTime.UtcNow, "EducationStreams"),
            new(2, "invalid_sub", "Bad", null, null, DateTime.UtcNow, "NonExistentSubscription"),
        ], [], []);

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
        var dto = new DataExportDto(DateTime.UtcNow, 2,
        [
            new(1, "valid", "Valid", null, null, DateTime.UtcNow, "EducationStreams"),
            new(2, "numeric", "Numeric", null, null, DateTime.UtcNow, "999"),
        ], [], []);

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
        var dto = new DataExportDto(DateTime.UtcNow, 2,
        [
            new(1, "valid", "Valid", null, null, DateTime.UtcNow, "None"),
            new(2, "", "Empty", null, null, DateTime.UtcNow, "None"),
            new(3, "bad_sub", "Bad", null, null, DateTime.UtcNow, "FakeSubscription"),
        ], [], []);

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
