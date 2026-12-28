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
    bool IsAvailable = true,
    int PositionX = 0,
    int PositionY = 0,
    int RefreshRate = 0,
    int Orientation = 0)
{
    public string Resolution => $"{Width} × {Height}";
    public string DpiLabel => $"{DpiScale:0.#}×";
    public string RefreshRateLabel => RefreshRate > 0 ? $"{RefreshRate} Гц" : "Частота неизвестна";
    public string PositionLabel => $"X {PositionX}, Y {PositionY}";
}

public sealed record DisplaySnapshot(
    DateTimeOffset ScannedAt,
    IReadOnlyList<MonitorSnapshot> Monitors)
{
    public int MonitorCount => Monitors.Count;
}

public sealed record DisplayChange(
    string DeviceName,
    string Label,
    string CurrentValue,
    string TargetValue,
    string Description,
    bool IsRisky = false);

public sealed record ApplyPreview(
    Guid ProfileId,
    string ProfileName,
    IReadOnlyList<DisplayChange> Changes,
    bool IsCompatible,
    string CompatibilityMessage)
{
    public bool HasChanges => Changes.Count > 0;
    public bool HasRiskyChanges => Changes.Any(change => change.IsRisky);
}

public sealed record ApplyResult(
    bool Success,
    string Message,
    IReadOnlyList<ProfileDisplay> Before,
    IReadOnlyList<ProfileDisplay> After,
    int NativeResultCode = 0);
