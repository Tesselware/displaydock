using DisplayDock.Core.Models;
using DisplayDock.Core.Services;

namespace DisplayDock.Tests;

public sealed class ProfileMapperTests
{
    [Fact]
    public void FromSnapshot_PreservesPositionAndRefreshRate()
    {
        var snapshot = new DisplaySnapshot(
            DateTimeOffset.UtcNow,
            new[]
            {
                new MonitorSnapshot("display-1", "Главный монитор", "\\\\.\\DISPLAY1", 2560, 1440, true, 1, "Display", true, 0, 0, 144, 0)
            });

        var result = ProfileMapper.FromSnapshot(snapshot);

        var display = Assert.Single(result);
        Assert.Equal(2560, display.Width);
        Assert.Equal(144, display.RefreshRate);
        Assert.True(display.IsPrimary);
    }

    [Fact]
    public void BuildCompatibility_ReturnsWarningWhenDeviceIsMissing()
    {
        var profile = new StoredProfile(
            Guid.NewGuid(),
            "Dock",
            "Office",
            "Совместим",
            DateTimeOffset.MinValue,
            DateTimeOffset.UtcNow,
            DateTimeOffset.UtcNow,
            new[] { new ProfileDisplay("\\\\.\\DISPLAY2", "Monitor 2", 1920, 1080, 0, 0, 0, 60, false) });
        var snapshot = new DisplaySnapshot(
            DateTimeOffset.UtcNow,
            new[] { new MonitorSnapshot("display-1", "Главный монитор", "\\\\.\\DISPLAY1", 1920, 1080, true, 1, "Display") });

        Assert.Equal("Требует проверки", ProfileMapper.BuildCompatibility(profile, snapshot));
    }
}
