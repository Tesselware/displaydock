namespace DisplayDock.Core.Models;

public sealed record AppSettings(
    bool IsDarkTheme = true,
    string LastSection = "Обзор");
