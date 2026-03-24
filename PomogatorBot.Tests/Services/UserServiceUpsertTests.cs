using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using PomogatorBot.Tests.Infrastructure.Entities;
using PomogatorBot.Web.Common.Subscriptions;
using PomogatorBot.Web.Infrastructure;
using PomogatorBot.Web.Infrastructure.Entities;
using PomogatorBot.Web.Services;

namespace PomogatorBot.Tests.Services;

[TestFixture]
public class UserServiceUpsertTests
{
    [SetUp]
    public void SetUp()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new(options);
    }

    [TearDown]
    public void TearDown()
    {
        _context.Dispose();
    }

    private TestApplicationDbContext _context = null!;

    private UserService CreateService()
    {
        return new(_context, null!, null!, null!, new NullLogger<UserService>());
    }

    [Test]
    public async Task UpsertUsersAsyncAddsNewUsers()
    {
        // Arrange
        var service = CreateService();
        var users = new List<PomogatorUser>
        {
            new()
            {
                UserId = 1,
                Username = "alice",
                FirstName = "Alice",
                CreatedAt = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                Subscriptions = Subscribes.EducationStreams,
            },
            new()
            {
                UserId = 2,
                Username = "bob",
                FirstName = "Bob",
                CreatedAt = new(2026, 2, 1, 0, 0, 0, DateTimeKind.Utc),
                Subscriptions = Subscribes.GameStreams,
            },
        };

        // Act
        var (added, updated) = await service.UpsertUsersAsync(users);

        // Assert
        using (Assert.EnterMultipleScope())
        {
            Assert.That(added, Is.EqualTo(2));
            Assert.That(updated, Is.Zero);
            Assert.That(await _context.Users.CountAsync(), Is.EqualTo(2));
        }
    }

    [Test]
    public async Task UpsertUsersAsyncUpdatesExistingUsers()
    {
        // Arrange
        _context.Users.Add(new()
        {
            UserId = 1,
            Username = "alice_old",
            FirstName = "OldAlice",
            CreatedAt = new(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            Subscriptions = Subscribes.None,
        });

        await _context.SaveChangesAsync();

        var service = CreateService();
        var users = new List<PomogatorUser>
        {
            new()
            {
                UserId = 1,
                Username = "alice_new",
                FirstName = "NewAlice",
                LastName = "Smith",
                Alias = "Ali",
                CreatedAt = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                Subscriptions = Subscribes.EducationStreams,
            },
        };

        // Act
        var (added, updated) = await service.UpsertUsersAsync(users);

        // Assert
        var user = await _context.Users.FindAsync(1L);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(added, Is.Zero);
            Assert.That(updated, Is.EqualTo(1));
            Assert.That(user!.Username, Is.EqualTo("alice_new"));
            Assert.That(user.FirstName, Is.EqualTo("NewAlice"));
            Assert.That(user.LastName, Is.EqualTo("Smith"));
            Assert.That(user.Alias, Is.EqualTo("Ali"));
            Assert.That(user.Subscriptions, Is.EqualTo(Subscribes.EducationStreams));
            Assert.That(user.CreatedAt, Is.EqualTo(new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)));
        }
    }

    [Test]
    public async Task UpsertUsersAsyncMixedAddAndUpdate()
    {
        // Arrange
        _context.Users.Add(new()
        {
            UserId = 1,
            Username = "existing",
            FirstName = "Existing",
            CreatedAt = DateTime.UtcNow,
            Subscriptions = Subscribes.None,
        });

        await _context.SaveChangesAsync();

        var service = CreateService();
        var users = new List<PomogatorUser>
        {
            new()
            {
                UserId = 1,
                Username = "updated",
                FirstName = "Updated",
                CreatedAt = DateTime.UtcNow,
                Subscriptions = Subscribes.GameStreams,
            },
            new()
            {
                UserId = 2,
                Username = "new_user",
                FirstName = "New",
                CreatedAt = DateTime.UtcNow,
                Subscriptions = Subscribes.EducationStreams,
            },
        };

        // Act
        var (added, updated) = await service.UpsertUsersAsync(users);

        // Assert
        using (Assert.EnterMultipleScope())
        {
            Assert.That(added, Is.EqualTo(1));
            Assert.That(updated, Is.EqualTo(1));
            Assert.That(await _context.Users.CountAsync(), Is.EqualTo(2));
        }
    }

    [Test]
    public async Task UpsertUsersAsyncEmptyListReturnsZeros()
    {
        // Arrange
        var service = CreateService();

        // Act
        var (added, updated) = await service.UpsertUsersAsync([]);

        // Assert
        using (Assert.EnterMultipleScope())
        {
            Assert.That(added, Is.Zero);
            Assert.That(updated, Is.Zero);
        }
    }
}
