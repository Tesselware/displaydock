using DisplayDock.Core.Models;
using DisplayDock.Infrastructure;

namespace DisplayDock.Tests;

public sealed class ConfiguratorPreviewTests
{
    [Fact]
    public async Task BuildPreview_ReportsResolutionAndPositionChanges()
    {
        var configurator = new WindowsDisplayConfigurator();
        var current = new DisplaySnapshot(
            DateTimeOffset.UtcNow,
            new[] { new MonitorSnapshot("display-1", "Главный монитор", "\\\\.\\DISPLAY1", 1920, 1080, true, 1, "Display", true, 0, 0, 60, 0) });
        var profile = new StoredProfile(
            Guid.NewGuid(),
            "4K office",
            "Office",
            "Совместим",
            DateTimeOffset.MinValue,
            DateTimeOffset.UtcNow,
            DateTimeOffset.UtcNow,
            new[] { new ProfileDisplay("\\\\.\\DISPLAY1", "Главный монитор", 3840, 2160, 100, 0, 0, 60, true) });

        var preview = await configurator.BuildPreviewAsync(profile, current);

        Assert.Equal(2, preview.Changes.Count);
        Assert.Contains(preview.Changes, change => change.Description == "Разрешение дисплея");
        Assert.Contains(preview.Changes, change => change.Description == "Положение дисплея");
    }
}
