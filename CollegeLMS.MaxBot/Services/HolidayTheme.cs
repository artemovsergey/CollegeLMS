namespace CollegeLMS.MaxBot.Services;

/// <summary>
/// Новогоднее оформление сообщений бота. Чистые функции без состояния:
/// включается флагом <see cref="MaxBotOptions.NewYearTheme"/>, поэтому
/// оформление можно выключить без изменения кода.
/// </summary>
public static class HolidayTheme
{
    public const string Tree = "🎄";
    public const string Snowflake = "❄️";
    public const string Santa = "🎅";

    /// <summary>Заголовок экрана: «🎄 Главное меню ❄️».</summary>
    public static string Title(string title, bool enabled) =>
        enabled ? $"{Tree} {title} {Snowflake}" : title;

    /// <summary>Снежинка после заголовка экрана: «Настройки ❄️».</summary>
    public static string Suffix(string title, bool enabled) =>
        enabled ? $"{title} {Snowflake}" : title;

    /// <summary>Поздравление для приветствия и меню; пусто, когда тема выключена.</summary>
    public static string Greeting(bool enabled) =>
        enabled ? $"{Santa} С наступающим Новым годом!" : "";

    /// <summary>Ёлочка перед строкой заголовка дайджеста.</summary>
    public static string Prefix(string line, bool enabled) => enabled ? $"{Tree} {line}" : line;
}
