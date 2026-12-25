using CollegeLMS.MaxBot.Clients;
using CollegeLMS.MaxBot.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace CollegeLMS.MaxBot.Services;

/// <summary>
/// Поздравление с Новым годом 31 декабря вечером.
///
/// Рассылается один раз на чат в год: отметки хранятся в таблице
/// new_year_greetings (создаётся идемпотентным raw SQL в Program.cs, потому
/// что EnsureCreated не добавляет таблицы в существующую БД). Если отправка
/// не удалась, отметка удаляется и чат получит поздравление при следующей
/// попытке. Уважает отключённые уведомления и выключенную новогоднюю тему.
/// </summary>
public class NewYearGreeter(
    IServiceProvider sp,
    TimeZoneInfo tz,
    IOptions<MaxBotOptions> options,
    ILogger<NewYearGreeter> logger
) : BackgroundService
{
    private readonly IServiceProvider _sp = sp;
    private readonly TimeZoneInfo _tz = tz;
    private readonly MaxBotOptions _options = options.Value;
    private readonly ILogger<NewYearGreeter> _logger = logger;

    /// <summary>Пора поздравлять: 31 декабря и уже наступил заданный вечерний час.</summary>
    public static bool IsDue(DateTime now, TimeSpan time) =>
        now.Month == 12 && now.Day == 31 && now.TimeOfDay >= time;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            var now = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, _tz);
            var target = new TimeSpan(
                _options.NewYearGreetingHour,
                _options.NewYearGreetingMinute,
                0
            );

            if (_options.NewYearTheme && IsDue(now, target))
            {
                try
                {
                    await SendGreetingsAsync(now.Year, stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    return;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Сбой рассылки новогоднего поздравления");
                }

                // Отметки в БД не дадут продублировать; ждём сутки до следующего года.
                await DelaySafe(TimeSpan.FromHours(1), stoppingToken);
            }
            else
            {
                await DelaySafe(TimeSpan.FromMinutes(5), stoppingToken);
            }
        }
    }

    private static async Task DelaySafe(TimeSpan delay, CancellationToken ct)
    {
        try
        {
            await Task.Delay(delay, ct);
        }
        catch (OperationCanceledException)
        {
            // Остановка приложения — штатное завершение.
        }
    }

    private async Task SendGreetingsAsync(int year, CancellationToken ct)
    {
        using var scope = _sp.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<MaxBotDbContext>();
        var max = scope.ServiceProvider.GetRequiredService<MaxApiClient>();

        var chatIds = await db
            .UserSettings.AsNoTracking()
            .Where(x => x.NotifyEnabled)
            .Select(x => x.MaxChatId)
            .Distinct()
            .ToListAsync(ct);

        if (chatIds.Count == 0)
            return;

        _logger.LogInformation("Новогоднее поздравление: получателей {Count}", chatIds.Count);
        var text = MessageFormatter.FormatNewYearGreeting();

        foreach (var chatId in chatIds)
        {
            ct.ThrowIfCancellationRequested();

            var inserted = await db.Database.ExecuteSqlInterpolatedAsync(
                $"""
                INSERT INTO new_year_greetings (max_chat_id, year, sent_at)
                VALUES ({chatId}, {year}, now())
                ON CONFLICT DO NOTHING
                """,
                ct
            );
            if (inserted == 0)
                continue;

            try
            {
                await max.SendMessageAsync(chatId, text, ct: ct);
                await Task.Delay(500, ct);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Поздравление не доставлено чату {ChatId}", chatId);
                await db.Database.ExecuteSqlInterpolatedAsync(
                    $"DELETE FROM new_year_greetings WHERE max_chat_id = {chatId} AND year = {year}",
                    ct
                );
            }
        }
    }
}
