// PomogatorBot.Web/Commands/ExportCommandHandler.cs
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using PomogatorBot.Web.Common.Configuration;
using PomogatorBot.Web.Common.Constants;
using PomogatorBot.Web.Infrastructure;
using Telegram.Bot;

namespace PomogatorBot.Web.Commands;

public class ExportCommandHandler(
    IOptions<AdminConfiguration> adminOptions,
    ApplicationDbContext dbContext,
    ITelegramBotClient botClient)
    : AdminRequiredCommandHandler(adminOptions), ICommandMetadata
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
    };

    public static CommandMetadata Metadata { get; } = new("export", "Экспорт данных", true);

    public override string Command => Metadata.Command;

    protected override async Task<BotResponse> HandleAdminCommandAsync(Message message, CancellationToken cancellationToken)
    {
        var users = await dbContext.Users
            .OrderByDescending(x => x.CreatedAt)
            .ToListAsync(cancellationToken);

        var broadcasts = await dbContext.BroadcastHistory
            .OrderByDescending(x => x.StartedAt)
            .ToListAsync(cancellationToken);

        var externalClients = await dbContext.ExternalClients
            .OrderByDescending(x => x.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        var export = DataExportDto.FromData(users, broadcasts, externalClients);
        var json = JsonSerializer.Serialize(export, JsonOptions);
        var bytes = Encoding.UTF8.GetBytes(json);

        var fileName = $"pomogator-data-{DateTime.UtcNow:yyyy-MM-dd}.json";

        using var stream = new MemoryStream(bytes);
        await botClient.SendDocument(message.Chat.Id,
            new InputFileStream(stream, fileName),
            cancellationToken: cancellationToken);

        var parts = new List<string>();

        if (users.Count > 0)
            parts.Add($"{users.Count} пользователей");

        if (broadcasts.Count > 0)
            parts.Add($"{broadcasts.Count} рассылок");

        if (externalClients.Count > 0)
            parts.Add($"{externalClients.Count} клиентов API");

        var statsMessage = parts.Count > 0
            ? $"{Emoji.Success} Экспортировано: {string.Join(", ", parts)}"
            : $"{Emoji.Info} Данных нет";

        return new(statsMessage);
    }
}
