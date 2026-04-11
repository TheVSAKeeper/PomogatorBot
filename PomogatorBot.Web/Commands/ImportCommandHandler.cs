using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using PomogatorBot.Web.Common.Configuration;
using PomogatorBot.Web.Common.Constants;
using PomogatorBot.Web.Infrastructure;
using System.Text.Json;
using Telegram.Bot;

namespace PomogatorBot.Web.Commands;

public class ImportCommandHandler(
    IOptions<AdminConfiguration> adminOptions,
    ApplicationDbContext dbContext,
    ITelegramBotClient botClient)
    : AdminRequiredCommandHandler(adminOptions), ICommandMetadata
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
    };

    public static CommandMetadata Metadata { get; } = new("import", "Импорт данных", true);

    public override string Command => Metadata.Command;

    protected override async Task<BotResponse> HandleAdminCommandAsync(Message message, CancellationToken cancellationToken)
    {
        if (message.Document == null)
        {
            return new($"{Emoji.Info} Отправьте JSON-файл с подписью /import");
        }

        var file = await botClient.GetFile(message.Document.FileId, cancellationToken);

        using var stream = new MemoryStream();
        await botClient.DownloadFile(file.FilePath!, stream, cancellationToken);
        stream.Position = 0;

        DataExportDto? dto;

        try
        {
            dto = await JsonSerializer.DeserializeAsync<DataExportDto>(stream, JsonOptions, cancellationToken);
        }
        catch (JsonException)
        {
            return new($"{Emoji.Error} Ошибка: не удалось прочитать файл");
        }

        if (dto == null)
        {
            return new($"{Emoji.Error} Ошибка: не удалось прочитать файл");
        }

        if (dto.Version is not (1 or 2))
        {
            return new($"{Emoji.Error} Ошибка: неподдерживаемый формат файла (версия {dto.Version})");
        }

        var results = new List<string>();

        var usersResult = await UpsertUsersAsync(dto, cancellationToken);
        if (usersResult != null)
            results.Add(usersResult);

        var broadcastsResult = await UpsertBroadcastsAsync(dto, cancellationToken);
        if (broadcastsResult != null)
            results.Add(broadcastsResult);

        var clientsResult = await UpsertExternalClientsAsync(dto, cancellationToken);
        if (clientsResult != null)
            results.Add(clientsResult);

        if (results.Count == 0)
        {
            return new($"{Emoji.Info} Файл не содержит данных для импорта");
        }

        return new($"{Emoji.Success} Импорт завершён:\n{string.Join("\n", results)}");
    }

    private async Task<string?> UpsertUsersAsync(DataExportDto dto, CancellationToken cancellationToken)
    {
        if (dto.Users.Count == 0)
            return null;

        var validUsers = dto.ToUsers();
        var skipped = dto.Users.Count - validUsers.Count;

        if (validUsers.Count == 0)
            return $"  Пользователи: все {dto.Users.Count} невалидны";

        var (added, updated) = await UpsertEntitiesAsync(
            dbContext.Users, validUsers, u => u.UserId, cancellationToken);

        var result = $"  Пользователи: +{added}, обновлено {updated}";
        if (skipped > 0)
            result += $", пропущено {skipped}";

        return result;
    }

    private async Task<string?> UpsertBroadcastsAsync(DataExportDto dto, CancellationToken cancellationToken)
    {
        var validBroadcasts = dto.ToBroadcasts();

        if (validBroadcasts.Count == 0)
            return null;

        var skipped = (dto.Broadcasts?.Count ?? 0) - validBroadcasts.Count;

        var (added, updated) = await UpsertEntitiesAsync(
            dbContext.BroadcastHistory, validBroadcasts, b => b.Id, cancellationToken);

        var result = $"  Рассылки: +{added}, обновлено {updated}";
        if (skipped > 0)
            result += $", пропущено {skipped}";

        return result;
    }

    private async Task<string?> UpsertExternalClientsAsync(DataExportDto dto, CancellationToken cancellationToken)
    {
        var validClients = dto.ToExternalClients();

        if (validClients.Count == 0)
            return null;

        var skipped = (dto.ExternalClients?.Count ?? 0) - validClients.Count;

        var (added, updated) = await UpsertEntitiesAsync(
            dbContext.ExternalClients, validClients, c => c.Id, cancellationToken);

        var result = $"  Клиенты API: +{added}, обновлено {updated}";
        if (skipped > 0)
            result += $", пропущено {skipped}";

        return result;
    }

    private async Task<(int Added, int Updated)> UpsertEntitiesAsync<TEntity, TKey>(
        DbSet<TEntity> dbSet,
        List<TEntity> entities,
        Func<TEntity, TKey> keySelector,
        CancellationToken cancellationToken) where TEntity : class
    {
        var added = 0;
        var updated = 0;

        foreach (var entity in entities)
        {
            var key = keySelector(entity);
            var existing = await dbSet.FindAsync([key], cancellationToken);

            if (existing == null)
            {
                await dbSet.AddAsync(entity, cancellationToken);
                added++;
            }
            else
            {
                dbContext.Entry(existing).CurrentValues.SetValues(entity);
                updated++;
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return (added, updated);
    }
}
