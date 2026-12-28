using System.Runtime.InteropServices;
using DisplayDock.Core.Contracts;
using DisplayDock.Core.Models;
using DisplayDock.Core.Services;

namespace DisplayDock.Infrastructure;

public sealed class WindowsDisplayConfigurator : IDisplayConfigurator
{
    private const int EnumCurrentSettings = -1;
    private const int DmPosition = 0x20;
    private const int DmDisplayOrientation = 0x80;
    private const int DmPelsWidth = 0x80000;
    private const int DmPelsHeight = 0x100000;
    private const int DmDisplayFrequency = 0x400000;
    private const uint CdsUpdateRegistry = 0x00000001;
    private const uint CdsNoReset = 0x10000000;
    private const int DispChangeSuccessful = 0;

    public Task<ApplyPreview> BuildPreviewAsync(StoredProfile profile, DisplaySnapshot current, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var currentByName = current.Monitors.ToDictionary(monitor => monitor.DeviceName, StringComparer.OrdinalIgnoreCase);
        var changes = new List<DisplayChange>();

        foreach (var target in profile.Displays)
        {
            if (!currentByName.TryGetValue(target.DeviceName, out var currentMonitor))
            {
                changes.Add(new DisplayChange(target.DeviceName, target.Label, "Устройство не найдено", target.Resolution, "Профиль содержит дисплей, которого сейчас нет", true));
                continue;
            }

            if (currentMonitor.Width != target.Width || currentMonitor.Height != target.Height)
            {
                changes.Add(new DisplayChange(target.DeviceName, target.Label, currentMonitor.Resolution, target.Resolution, "Разрешение дисплея"));
            }

            if (currentMonitor.PositionX != target.PositionX || currentMonitor.PositionY != target.PositionY)
            {
                changes.Add(new DisplayChange(target.DeviceName, target.Label, currentMonitor.PositionLabel, target.PositionLabel, "Положение дисплея"));
            }

            if (target.Orientation != currentMonitor.Orientation)
            {
                changes.Add(new DisplayChange(target.DeviceName, target.Label, $"Ориентация {currentMonitor.Orientation}", $"Ориентация {target.Orientation}", "Ориентация дисплея", true));
            }

            if (target.RefreshRate > 0 && currentMonitor.RefreshRate != target.RefreshRate)
            {
                changes.Add(new DisplayChange(target.DeviceName, target.Label, currentMonitor.RefreshRateLabel, $"{target.RefreshRate} Гц", "Частота обновления", true));
            }
        }

        var compatible = profile.Displays.Count == current.Monitors.Count
            && profile.Displays.All(display => currentByName.ContainsKey(display.DeviceName));
        var compatibilityMessage = compatible
            ? "Все устройства профиля подключены."
            : "Часть устройств отсутствует или порядок дисплеев изменился.";

        return Task.FromResult(new ApplyPreview(profile.Id, profile.Name, changes, compatible, compatibilityMessage));
    }

    public Task<ApplyResult> ApplyAsync(StoredProfile profile, DisplaySnapshot current, CancellationToken cancellationToken = default)
        => ApplyModesAsync(profile.Displays, current, cancellationToken);

    public Task<ApplyResult> RestoreAsync(IReadOnlyList<ProfileDisplay> target, DisplaySnapshot current, CancellationToken cancellationToken = default)
        => ApplyModesAsync(target, current, cancellationToken);

    private static Task<ApplyResult> ApplyModesAsync(IReadOnlyList<ProfileDisplay> target, DisplaySnapshot current, CancellationToken cancellationToken)
    {
        return Task.Run(() =>
        {
            cancellationToken.ThrowIfCancellationRequested();
            var before = ProfileMapper.FromSnapshot(current);
            var currentByName = current.Monitors.ToDictionary(monitor => monitor.DeviceName, StringComparer.OrdinalIgnoreCase);

            foreach (var desired in target)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (!currentByName.ContainsKey(desired.DeviceName))
                {
                    return new ApplyResult(false, $"Дисплей {desired.Label} не найден.", before, target, -1);
                }

                var mode = new DevMode { dmSize = (short)Marshal.SizeOf<DevMode>() };
                if (!EnumDisplaySettings(desired.DeviceName, EnumCurrentSettings, ref mode))
                {
                    return new ApplyResult(false, $"Не удалось прочитать текущий режим {desired.Label}.", before, target, Marshal.GetLastWin32Error());
                }

                mode.dmFields |= DmPosition | DmPelsWidth | DmPelsHeight | DmDisplayOrientation;
                mode.dmPosition = new PointL { X = desired.PositionX, Y = desired.PositionY };
                mode.dmPelsWidth = desired.Width;
                mode.dmPelsHeight = desired.Height;
                mode.dmDisplayOrientation = desired.Orientation;
                if (desired.RefreshRate > 0)
                {
                    mode.dmFields |= DmDisplayFrequency;
                    mode.dmDisplayFrequency = desired.RefreshRate;
                }

                var result = ChangeDisplaySettingsEx(desired.DeviceName, ref mode, IntPtr.Zero, CdsUpdateRegistry | CdsNoReset, IntPtr.Zero);
                if (result != DispChangeSuccessful)
                {
                    RestoreModes(before);
                    return new ApplyResult(false, $"Windows отклонила изменение для {desired.Label}.", before, target, result);
                }
            }

            var commitResult = ChangeDisplaySettingsEx(null, IntPtr.Zero, IntPtr.Zero, 0, IntPtr.Zero);
            if (commitResult != DispChangeSuccessful)
            {
                RestoreModes(before);
                return new ApplyResult(false, "Windows не смогла применить новую конфигурацию.", before, target, commitResult);
            }

            return new ApplyResult(true, $"Изменения применены для {target.Count} дисплеев.", before, target, commitResult);
        }, cancellationToken).WaitAsync(TimeSpan.FromSeconds(20), cancellationToken);
    }

    private static void RestoreModes(IReadOnlyList<ProfileDisplay> modes)
    {
        foreach (var desired in modes)
        {
            var mode = new DevMode { dmSize = (short)Marshal.SizeOf<DevMode>() };
            if (!EnumDisplaySettings(desired.DeviceName, EnumCurrentSettings, ref mode))
            {
                continue;
            }

            mode.dmFields |= DmPosition | DmPelsWidth | DmPelsHeight | DmDisplayOrientation;
            mode.dmPosition = new PointL { X = desired.PositionX, Y = desired.PositionY };
            mode.dmPelsWidth = desired.Width;
            mode.dmPelsHeight = desired.Height;
            mode.dmDisplayOrientation = desired.Orientation;
            if (desired.RefreshRate > 0)
            {
                mode.dmFields |= DmDisplayFrequency;
                mode.dmDisplayFrequency = desired.RefreshRate;
            }

            ChangeDisplaySettingsEx(desired.DeviceName, ref mode, IntPtr.Zero, CdsUpdateRegistry | CdsNoReset, IntPtr.Zero);
        }

        ChangeDisplaySettingsEx(null, IntPtr.Zero, IntPtr.Zero, 0, IntPtr.Zero);
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool EnumDisplaySettings(string? deviceName, int modeNum, ref DevMode devMode);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern int ChangeDisplaySettingsEx(string? deviceName, ref DevMode devMode, IntPtr hwnd, uint flags, IntPtr lParam);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern int ChangeDisplaySettingsEx(string? deviceName, IntPtr devMode, IntPtr hwnd, uint flags, IntPtr lParam);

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
