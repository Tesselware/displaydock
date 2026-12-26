namespace DisplayDock.App.ViewModels;

public sealed record DeviceRowViewModel(
    string Kind,
    string Name,
    string Detail,
    string Status,
    string Icon);
