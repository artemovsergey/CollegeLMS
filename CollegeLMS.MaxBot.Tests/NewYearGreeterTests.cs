using CollegeLMS.MaxBot.Services;

namespace CollegeLMS.MaxBot.Tests;

public class NewYearGreeterTests
{
    private static readonly TimeSpan Evening = new(20, 0, 0);

    [Theory]
    [InlineData(12, 31, 20, 0, true)]
    [InlineData(12, 31, 23, 59, true)]
    [InlineData(12, 31, 19, 59, false)]
    [InlineData(12, 30, 20, 0, false)]
    [InlineData(1, 1, 0, 5, false)]
    public void IsDue_SendsOnlyOnDecember31AfterEvening(
        int month,
        int day,
        int hour,
        int minute,
        bool expected
    )
    {
        var now = new DateTime(2026, month, day, hour, minute, 0);

        Assert.Equal(expected, NewYearGreeter.IsDue(now, Evening));
    }

    [Fact]
    public void FormatNewYearGreeting_ContainsTreeAndWish()
    {
        var text = MessageFormatter.FormatNewYearGreeting();

        Assert.Contains("🎄", text);
        Assert.Contains("С наступающим Новым годом", text);
    }
}
