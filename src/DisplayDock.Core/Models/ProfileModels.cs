namespace DisplayDock.Core.Models;

public sealed record ProfileSummary(
    Guid Id,
    string Name,
    string Workspace,
    int DisplayCount,
    string Compatibility,
    DateTimeOffset LastApplied,
    IReadOnlyList<string> DisplayLabels)
{
    public string DisplayCountLabel => $"{DisplayCount} {GetDisplayWord(DisplayCount)}";

    public string LastAppliedLabel => LastApplied == DateTimeOffset.MinValue
        ? "Еще не применялся"
        : $"Последнее применение {LastApplied.ToLocalTime():dd.MM.yyyy, HH:mm}";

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
    int DisplayCount,
    string Compatibility,
    DateTimeOffset LastApplied,
    IReadOnlyList<string> DisplayLabels);
