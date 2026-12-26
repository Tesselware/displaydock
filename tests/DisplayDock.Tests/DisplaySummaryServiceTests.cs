using DisplayDock.Core.Models;
using DisplayDock.Core.Services;

namespace DisplayDock.Tests;

public sealed class DisplaySummaryServiceTests
{
    [Fact]
    public void BuildSummary_UsesCorrectRussianPluralForTwoMonitors()
    {
        var snapshot = new DisplaySnapshot(
            DateTimeOffset.UtcNow,
            new[]
            {
                CreateMonitor("DISPLAY1", true),
                CreateMonitor("DISPLAY2", false)
            });

        var result = DisplaySummaryService.BuildSummary(snapshot);

        Assert.Equal("Подключено 2 монитора", result);
    }

    [Fact]
    public void BuildLayoutLabel_IdentifiesPrimaryDisplay()
    {
        var monitors = new[]
        {
            CreateMonitor("DISPLAY1", true),
            CreateMonitor("DISPLAY2", false)
        };

        var result = DisplaySummaryService.BuildLayoutLabel(monitors);

        Assert.Contains("Главный экран: Главный монитор", result, StringComparison.Ordinal);
    }

    private static MonitorSnapshot CreateMonitor(string id, bool isPrimary)
    {
        return new MonitorSnapshot(
            id,
            isPrimary ? "Главный монитор" : "Монитор 2",
            $"\\\\.\\{id}",
            2560,
            1440,
            isPrimary,
            1.0,
            "Системный дисплей");
    }
}
