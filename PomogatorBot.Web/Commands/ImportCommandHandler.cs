using Microsoft.Extensions.Options;
using PomogatorBot.Web.Common.Configuration;
using PomogatorBot.Web.Common.Constants;
using System.Text.Json;
using Telegram.Bot;

namespace PomogatorBot.Web.Commands;

public class ImportCommandHandler(
    IOptions<AdminConfiguration> adminOptions,
    UserService userService,
    ITelegramBotClient botClient)
    : AdminRequiredCommandHandler(adminOptions), ICommandMetadata
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
    };

    public static CommandMetadata Metadata { get; } = new("import", "Импорт пользователей", true);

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

        UserExportDto? dto;

        try
        {
            dto = await JsonSerializer.DeserializeAsync<UserExportDto>(stream, JsonOptions, cancellationToken);
        }
        catch (JsonException)
        {
            return new($"{Emoji.Error} Ошибка: не удалось прочитать файл");
        }

        if (dto == null)
        {
            return new($"{Emoji.Error} Ошибка: не удалось прочитать файл");
        }

        if (dto.Version != 1)
        {
            return new($"{Emoji.Error} Ошибка: неподдерживаемый формат файла (версия {dto.Version})");
        }

        if (dto.Users.Count == 0)
        {
            return new($"{Emoji.Info} Файл не содержит пользователей");
        }

        var validUsers = dto.ToUsers();
        var skipped = dto.Users.Count - validUsers.Count;

        if (validUsers.Count == 0)
        {
            return new($"{Emoji.Error} Все {dto.Users.Count} пользователей невалидны и были пропущены");
        }

        var (added, updated) = await userService.UpsertUsersAsync(validUsers, cancellationToken);

        var result = $"{Emoji.Success} Импорт завершён: добавлено {added}, обновлено {updated}";

        if (skipped > 0)
        {
            result += $", пропущено {skipped} с ошибками";
        }

        return new(result);
    }
}
