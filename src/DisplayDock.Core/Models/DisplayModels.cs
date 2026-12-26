namespace DisplayDock.Core.Models;

public sealed record MonitorSnapshot(
    string Id,
    string Name,
    string DeviceName,
    int Width,
    int Height,
    bool IsPrimary,
    double DpiScale,
    string ConnectionType,
    bool IsAvailable = true)
{
    public string Resolution => $"{Width} × {Height}";
    public string DpiLabel => $"{DpiScale:0.#}×";
}

public sealed record DisplaySnapshot(
    DateTimeOffset ScannedAt,
    IReadOnlyList<MonitorSnapshot> Monitors)
{
    public int MonitorCount => Monitors.Count;
}
