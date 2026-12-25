using CollegeLMS.MaxBot.Services;

namespace CollegeLMS.MaxBot.Tests;

public class HolidayThemeTests
{
    [Fact]
    public void Title_Enabled_Decorates()
    {
        HolidayTheme.Title("Главное меню", enabled: true).Should().Be("🎄 Главное меню ❄️");
    }

    [Fact]
    public void Title_Disabled_ReturnsOriginal()
    {
        HolidayTheme.Title("Главное меню", enabled: false).Should().Be("Главное меню");
    }

    [Fact]
    public void Greeting_Enabled_HasWish()
    {
        HolidayTheme.Greeting(enabled: true).Should().Contain("С наступающим Новым годом");
    }

    [Fact]
    public void Greeting_Disabled_IsEmpty()
    {
        HolidayTheme.Greeting(enabled: false).Should().BeEmpty();
    }

    [Fact]
    public void Suffix_Enabled_AppendsSnowflake()
    {
        HolidayTheme.Suffix("Настройки", enabled: true).Should().Be("Настройки ❄️");
    }

    [Fact]
    public void Suffix_Disabled_ReturnsOriginal()
    {
        HolidayTheme.Suffix("Настройки", enabled: false).Should().Be("Настройки");
    }

    [Fact]
    public void Prefix_Enabled_PrependsTree()
    {
        HolidayTheme.Prefix("📋 Понедельник", enabled: true).Should().Be("🎄 📋 Понедельник");
    }

    [Fact]
    public void Prefix_Disabled_ReturnsOriginal()
    {
        HolidayTheme.Prefix("📋 Понедельник", enabled: false).Should().Be("📋 Понедельник");
    }

    [Fact]
    public void Options_ThemeEnabledByDefault()
    {
        new MaxBotOptions().NewYearTheme.Should().BeTrue();
    }
}
