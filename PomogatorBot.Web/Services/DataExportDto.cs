using PomogatorBot.Web.Infrastructure.Entities;

namespace PomogatorBot.Web.Services;

public record DataExportDto(
    DateTime ExportedAt,
    int Version,
    List<DataExportDto.UserDto> Users,
    List<DataExportDto.BroadcastDto>? Broadcasts,
    List<DataExportDto.ExternalClientDto>? ExternalClients)
{
    public static DataExportDto FromData(
        List<PomogatorUser> users,
        List<BroadcastHistory> broadcasts,
        List<ExternalClientEntity> externalClients)
    {
        return new(
            DateTime.UtcNow,
            2,
            users.Select(u => new UserDto(
                u.UserId, u.Username, u.FirstName, u.LastName,
                u.Alias, u.CreatedAt, u.Subscriptions.ToString())).ToList(),
            broadcasts.Select(b => new BroadcastDto(
                b.Id, b.MessageText, b.StartedAt, b.CompletedAt,
                b.AdminUserId, b.TotalRecipients, b.SuccessfulDeliveries,
                b.FailedDeliveries, b.Status.ToString(), b.ErrorSummary,
                b.MessageEntities)).ToList(),
            externalClients.Select(c => new ExternalClientDto(
                c.Id, c.Name, c.IsEnabled, c.CreatedAtUtc,
                c.CreatedByAdminUserId, c.RevokedAtUtc, c.LastUsedAtUtc,
                c.UsageCount, c.KeyHash)).ToList());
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

    public List<BroadcastHistory> ToBroadcasts()
    {
        return (Broadcasts ?? [])
            .Where(b => !string.IsNullOrWhiteSpace(b.MessageText)
                        && Enum.TryParse<BroadcastStatus>(b.Status, true, out _))
            .Select(b => new BroadcastHistory
            {
                Id = b.Id,
                MessageText = b.MessageText,
                StartedAt = b.StartedAt,
                CompletedAt = b.CompletedAt,
                AdminUserId = b.AdminUserId,
                TotalRecipients = b.TotalRecipients,
                SuccessfulDeliveries = b.SuccessfulDeliveries,
                FailedDeliveries = b.FailedDeliveries,
                Status = Enum.Parse<BroadcastStatus>(b.Status, true),
                ErrorSummary = b.ErrorSummary,
                MessageEntities = b.MessageEntities,
            })
            .ToList();
    }

    public List<ExternalClientEntity> ToExternalClients()
    {
        return (ExternalClients ?? [])
            .Where(c => !string.IsNullOrWhiteSpace(c.Name)
                        && !string.IsNullOrWhiteSpace(c.KeyHash))
            .Select(c => new ExternalClientEntity
            {
                Id = c.Id,
                Name = c.Name,
                IsEnabled = c.IsEnabled,
                CreatedAtUtc = c.CreatedAtUtc,
                CreatedByAdminUserId = c.CreatedByAdminUserId,
                RevokedAtUtc = c.RevokedAtUtc,
                LastUsedAtUtc = c.LastUsedAtUtc,
                UsageCount = c.UsageCount,
                KeyHash = c.KeyHash,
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

    public record BroadcastDto(
        long Id,
        string MessageText,
        DateTime StartedAt,
        DateTime? CompletedAt,
        long? AdminUserId,
        int TotalRecipients,
        int SuccessfulDeliveries,
        int FailedDeliveries,
        string Status,
        string? ErrorSummary,
        MessageEntity[]? MessageEntities);

    public record ExternalClientDto(
        Guid Id,
        string Name,
        bool IsEnabled,
        DateTime CreatedAtUtc,
        long? CreatedByAdminUserId,
        DateTime? RevokedAtUtc,
        DateTime? LastUsedAtUtc,
        long UsageCount,
        string KeyHash);
}
