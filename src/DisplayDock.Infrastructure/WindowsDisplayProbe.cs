using System.Runtime.InteropServices;
using System.Windows.Forms;
using DisplayDock.Core.Contracts;
using DisplayDock.Core.Models;

namespace DisplayDock.Infrastructure;

public sealed class WindowsDisplayProbe : IDisplayProbe
{
    private const int EnumCurrentSettings = -1;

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

        var monitors = screens.Select((screen, index) => CreateSnapshot(screen, index)).ToArray();
        return new DisplaySnapshot(DateTimeOffset.Now, monitors);
    }

    private static MonitorSnapshot CreateSnapshot(Screen screen, int index)
    {
        var mode = new DevMode
        {
            dmSize = (short)Marshal.SizeOf<DevMode>()
        };

        var hasMode = EnumDisplaySettings(screen.DeviceName, EnumCurrentSettings, ref mode);
        var normalized = NormalizeDeviceId(screen.DeviceName, index);
        var width = hasMode && mode.dmPelsWidth > 0 ? mode.dmPelsWidth : screen.Bounds.Width;
        var height = hasMode && mode.dmPelsHeight > 0 ? mode.dmPelsHeight : screen.Bounds.Height;
        var x = hasMode ? mode.dmPosition.X : screen.Bounds.Left;
        var y = hasMode ? mode.dmPosition.Y : screen.Bounds.Top;
        var frequency = hasMode && mode.dmDisplayFrequency > 0 ? mode.dmDisplayFrequency : 0;
        var orientation = hasMode ? mode.dmDisplayOrientation : 0;

        return new MonitorSnapshot(
            normalized,
            screen.Primary ? "Главный монитор" : $"Монитор {index + 1}",
            screen.DeviceName,
            width,
            height,
            screen.Primary,
            1.0,
            "Системный дисплей",
            true,
            x,
            y,
            frequency,
            orientation);
    }

    private static string NormalizeDeviceId(string deviceName, int index)
    {
        var normalized = deviceName.Trim().Replace("\\", "-").Trim('-');
        return string.IsNullOrWhiteSpace(normalized) ? $"monitor-{index + 1}" : normalized;
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern bool EnumDisplaySettings(string? deviceName, int modeNum, ref DevMode devMode);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct DevMode
    {
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmDeviceName;
        public short dmSpecVersion;
        public short dmDriverVersion;
        public short dmSize;
        public short dmDriverExtra;
        public int dmFields;
        public PointL dmPosition;
        public int dmDisplayOrientation;
        public int dmDisplayFixedOutput;
        public short dmColor;
        public short dmDuplex;
        public short dmYResolution;
        public short dmTTOption;
        public short dmCollate;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmFormName;
        public short dmLogPixels;
        public int dmBitsPerPel;
        public int dmPelsWidth;
        public int dmPelsHeight;
        public int dmDisplayFlags;
        public int dmDisplayFrequency;
        public int dmICMMethod;
        public int dmICMIntent;
        public int dmMediaType;
        public int dmDitherType;
        public int dmReserved1;
        public int dmReserved2;
        public int dmPanningWidth;
        public int dmPanningHeight;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct PointL
    {
        public int X;
        public int Y;
    }
}
