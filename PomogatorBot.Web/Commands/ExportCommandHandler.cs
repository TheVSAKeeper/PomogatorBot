// PomogatorBot.Web/Commands/ExportCommandHandler.cs
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using PomogatorBot.Web.Common.Configuration;
using PomogatorBot.Web.Common.Constants;
using Telegram.Bot;

namespace PomogatorBot.Web.Commands;

public class ExportCommandHandler(
    IOptions<AdminConfiguration> adminOptions,
    UserService userService,
    ITelegramBotClient botClient)
    : AdminRequiredCommandHandler(adminOptions), ICommandMetadata
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
    };

    public static CommandMetadata Metadata { get; } = new("export", "Экспорт пользователей", true);

    public override string Command => Metadata.Command;

    protected override async Task<BotResponse> HandleAdminCommandAsync(Message message, CancellationToken cancellationToken)
    {
        var users = await userService.GetAllUsersAsync(cancellationToken);
        var export = UserExportDto.FromUsers(users);
        var json = JsonSerializer.Serialize(export, JsonOptions);
        var bytes = Encoding.UTF8.GetBytes(json);

        var fileName = $"pomogator-users-{DateTime.UtcNow:yyyy-MM-dd}.json";

        using var stream = new MemoryStream(bytes);
        await botClient.SendDocument(message.Chat.Id,
            new InputFileStream(stream, fileName),
            cancellationToken: cancellationToken);

        var statsMessage = users.Count > 0
            ? $"{Emoji.Success} Экспортировано {users.Count} пользователей"
            : $"{Emoji.Info} Пользователей нет";

        return new(statsMessage);
    }
}
