namespace DisplayDock.Core.Models;

public sealed record AppSettings(
    bool IsDarkTheme = true,
    string LastSection = "Обзор",
    bool ConfirmBeforeApply = true,
    Guid? LastAppliedProfileId = null,
    bool RememberLastProfile = true,
    bool HotkeysEnabled = true,
    bool HasCompletedOnboarding = false);
