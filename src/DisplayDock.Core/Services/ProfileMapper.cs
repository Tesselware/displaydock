using DisplayDock.Core.Models;

namespace DisplayDock.Core.Services;

public static class ProfileMapper
{
    public static IReadOnlyList<ProfileDisplay> FromSnapshot(DisplaySnapshot snapshot)
    {
        return snapshot.Monitors
            .Select(monitor => new ProfileDisplay(
                monitor.DeviceName,
                monitor.Name,
                monitor.Width,
                monitor.Height,
                monitor.PositionX,
                monitor.PositionY,
                monitor.Orientation,
                monitor.RefreshRate,
                monitor.IsPrimary))
            .ToArray();
    }

    public static ProfileSummary ToSummary(StoredProfile profile)
    {
        return new ProfileSummary(
            profile.Id,
            profile.Name,
            profile.Workspace,
            profile.DisplayCount,
            profile.Compatibility,
            profile.LastApplied,
            profile.Displays.Select(display => display.Label).ToArray(),
            profile.CreatedAt,
            profile.UpdatedAt);
    }

    public static string BuildCompatibility(StoredProfile profile, DisplaySnapshot current)
    {
        if (profile.Displays.Count != current.Monitors.Count)
        {
            return "Требует проверки";
        }

        var currentNames = current.Monitors.Select(monitor => monitor.DeviceName).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return profile.Displays.All(display => currentNames.Contains(display.DeviceName))
            ? "Совместим"
            : "Требует проверки";
    }
}
