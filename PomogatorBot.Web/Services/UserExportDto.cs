using PomogatorBot.Web.Infrastructure.Entities;

namespace PomogatorBot.Web.Services;

public record UserExportDto(
    DateTime ExportedAt,
    int Version,
    List<UserExportDto.UserDto> Users)
{
    public static UserExportDto FromUsers(List<PomogatorUser> users)
    {
        return new(DateTime.UtcNow,
            1,
            users.Select(u => new UserDto(u.UserId,
                    u.Username,
                    u.FirstName,
                    u.LastName,
                    u.Alias,
                    u.CreatedAt,
                    u.Subscriptions.ToString()))
                .ToList());
    }

    public List<PomogatorUser> ToUsers()
    {
        return Users
            .Where(u => !string.IsNullOrWhiteSpace(u.Username)
                        && Enum.TryParse<Subscribes>(u.Subscriptions, true, out var parsed)
                        && !int.TryParse(u.Subscriptions.Trim(), out _)
                        && parsed <= Subscribes.All)
            .Select(u => new PomogatorUser
            {
                UserId = u.UserId,
                Username = u.Username,
                FirstName = u.FirstName,
                LastName = u.LastName,
                Alias = u.Alias,
                CreatedAt = u.CreatedAt,
                Subscriptions = Enum.Parse<Subscribes>(u.Subscriptions, true),
            })
            .ToList();
    }

    public record UserDto(
        long UserId,
        string Username,
        string FirstName,
        string? LastName,
        string? Alias,
        DateTime CreatedAt,
        string Subscriptions);
}
