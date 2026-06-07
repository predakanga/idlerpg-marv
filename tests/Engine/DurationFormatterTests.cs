using Marv.Plugins.IdleRpg.Engine;
using Xunit;

namespace Marv.Plugins.IdleRpg.Tests.Engine;

public class DurationFormatterTests
{
    [Fact]
    public void Format_Zero()
    {
        Assert.Equal("0 days, 00:00:00", DurationFormatter.Format(0));
    }

    [Fact]
    public void Format_OneDay()
    {
        Assert.Equal("1 day, 00:00:00", DurationFormatter.Format(86400));
    }

    [Fact]
    public void Format_TwoDays()
    {
        Assert.Equal("2 days, 00:00:00", DurationFormatter.Format(172800));
    }

    [Fact]
    public void Format_Complex()
    {
        // 1 day, 2 hours, 3 minutes, 4 seconds = 86400 + 7200 + 180 + 4 = 93784
        Assert.Equal("1 day, 02:03:04", DurationFormatter.Format(93784));
    }

    [Fact]
    public void Format_600Seconds()
    {
        Assert.Equal("0 days, 00:10:00", DurationFormatter.Format(600));
    }

    [Fact]
    public void Format_Negative_ReturnsNA()
    {
        Assert.Equal("NA (-5)", DurationFormatter.Format(-5));
    }
}
