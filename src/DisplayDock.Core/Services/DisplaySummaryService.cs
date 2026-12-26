using DisplayDock.Core.Models;

namespace DisplayDock.Core.Services;

public static class DisplaySummaryService
{
    public static string BuildSummary(DisplaySnapshot snapshot)
    {
        return snapshot.MonitorCount switch
        {
            0 => "Мониторы не обнаружены",
            1 => "Подключен 1 монитор",
            2 or 3 or 4 => $"Подключено {snapshot.MonitorCount} монитора",
            _ => $"Подключено {snapshot.MonitorCount} мониторов"
        };
    }

    public static string BuildLayoutLabel(IReadOnlyCollection<MonitorSnapshot> monitors)
    {
        if (monitors.Count == 0)
        {
            return "Схема рабочего места пока пуста";
        }

        var primary = monitors.FirstOrDefault(monitor => monitor.IsPrimary);
        var primaryLabel = primary is null ? "Главный экран не определен" : $"Главный экран: {primary.Name}";
        return $"{monitors.Count} {GetDisplayWord(monitors.Count)} · {primaryLabel}";
    }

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
