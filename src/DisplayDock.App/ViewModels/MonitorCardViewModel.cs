using DisplayDock.Core.Models;

namespace DisplayDock.App.ViewModels;

public sealed class MonitorCardViewModel
{
    public MonitorCardViewModel(MonitorSnapshot monitor, int order)
    {
        Monitor = monitor;
        Order = order;
    }

    public MonitorSnapshot Monitor { get; }
    public int Order { get; }
    public string Name => Monitor.Name;
    public string Resolution => Monitor.Resolution;
    public string DpiLabel => Monitor.DpiLabel;
    public string DeviceName => Monitor.DeviceName;
    public string ConnectionType => Monitor.ConnectionType;
    public string RoleLabel => Monitor.IsPrimary ? "Основной экран" : "Расширение рабочего стола";
}
