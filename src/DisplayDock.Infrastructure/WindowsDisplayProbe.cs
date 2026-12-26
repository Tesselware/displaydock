using System.Windows.Forms;
using DisplayDock.Core.Contracts;
using DisplayDock.Core.Models;

namespace DisplayDock.Infrastructure;

/// <summary>
/// Read-only monitor discovery for the MVP. It uses the Windows desktop topology
/// exposed by System.Windows.Forms and does not change display settings.
/// </summary>
public sealed class WindowsDisplayProbe : IDisplayProbe
{
    public async Task<DisplaySnapshot> ScanAsync(CancellationToken cancellationToken = default)
    {
        await Task.Delay(160, cancellationToken).ConfigureAwait(false);
        cancellationToken.ThrowIfCancellationRequested();

        var screens = Screen.AllScreens
            .OrderByDescending(screen => screen.Primary)
            .ThenBy(screen => screen.Bounds.Left)
            .ThenBy(screen => screen.Bounds.Top)
            .ToArray();

        if (screens.Length == 0)
        {
            throw new InvalidOperationException("Windows не вернула список подключенных мониторов.");
        }

        var monitors = screens
            .Select((screen, index) => new MonitorSnapshot(
                Id: NormalizeDeviceId(screen.DeviceName, index),
                Name: screen.Primary ? "Главный монитор" : $"Монитор {index + 1}",
                DeviceName: screen.DeviceName,
                Width: screen.Bounds.Width,
                Height: screen.Bounds.Height,
                IsPrimary: screen.Primary,
                DpiScale: 1.0,
                ConnectionType: "Системный дисплей"))
            .ToArray();

        return new DisplaySnapshot(DateTimeOffset.Now, monitors);
    }

    private static string NormalizeDeviceId(string deviceName, int index)
    {
        var normalized = deviceName.Trim().Replace("\\", "-").Trim('-');
        return string.IsNullOrWhiteSpace(normalized) ? $"monitor-{index + 1}" : normalized;
    }
}
