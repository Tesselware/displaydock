namespace DisplayDock.Core.Models;

public sealed record ProfileDisplay(
    string DeviceName,
    string Label,
    int Width,
    int Height,
    int PositionX,
    int PositionY,
    int Orientation,
    int RefreshRate,
    bool IsPrimary)
{
    public string Resolution => $"{Width} × {Height}";
    public string PositionLabel => $"X {PositionX}, Y {PositionY}";
}

public sealed record ProfileSummary(
    Guid Id,
    string Name,
    string Workspace,
    int DisplayCount,
    string Compatibility,
    DateTimeOffset LastApplied,
    IReadOnlyList<string> DisplayLabels,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt)
{
    public string DisplayCountLabel => $"{DisplayCount} {GetDisplayWord(DisplayCount)}";

    public string LastAppliedLabel => LastApplied == DateTimeOffset.MinValue
        ? "Еще не применялся"
        : $"Последнее применение {LastApplied.ToLocalTime():dd.MM.yyyy, HH:mm}";

    public string UpdatedLabel => $"Обновлен {UpdatedAt.ToLocalTime():dd.MM.yyyy, HH:mm}";

    private static string GetDisplayWord(int count)
    {
        return count switch
        {
            1 => "дисплей",
            2 or 3 or 4 => "дисплея",
            _ => "дисплеев"
        };
    }
}

public sealed record StoredProfile(
    Guid Id,
    string Name,
    string Workspace,
    string Compatibility,
    DateTimeOffset LastApplied,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    IReadOnlyList<ProfileDisplay> Displays,
    bool IsFavorite = false)
{
    public int DisplayCount => Displays.Count;
}

public enum ApplyOutcome
{
    Applied,
    Undone,
    Failed
}

public sealed record ApplyHistoryEntry(
    Guid Id,
    DateTimeOffset Timestamp,
    string ProfileName,
    ApplyOutcome Outcome,
    string Message,
    IReadOnlyList<ProfileDisplay> Before,
    IReadOnlyList<ProfileDisplay> After,
    int NativeResultCode = 0)
{
    public string OutcomeLabel => Outcome switch
    {
        ApplyOutcome.Applied => "Применено",
        ApplyOutcome.Undone => "Отменено",
        _ => "Ошибка"
    };

    public string TimestampLabel => Timestamp.ToLocalTime().ToString("dd.MM.yyyy, HH:mm");
}
