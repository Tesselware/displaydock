using DisplayDock.Core.Models;

namespace DisplayDock.Core.Contracts;

public interface IDisplayProbe
{
    Task<DisplaySnapshot> ScanAsync(CancellationToken cancellationToken = default);
}

public interface IProfileStore
{
    Task<IReadOnlyList<ProfileSummary>> LoadAsync(CancellationToken cancellationToken = default);
    Task<StoredProfile?> LoadDetailsAsync(Guid id, CancellationToken cancellationToken = default);
    Task SaveAsync(StoredProfile profile, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

public interface IHistoryStore
{
    Task<IReadOnlyList<ApplyHistoryEntry>> LoadAsync(CancellationToken cancellationToken = default);
    Task SaveAsync(IReadOnlyList<ApplyHistoryEntry> history, CancellationToken cancellationToken = default);
}

public interface ISettingsStore
{
    Task<AppSettings> LoadAsync(CancellationToken cancellationToken = default);
    Task SaveAsync(AppSettings settings, CancellationToken cancellationToken = default);
}

public interface IDisplayConfigurator
{
    Task<ApplyPreview> BuildPreviewAsync(
        StoredProfile profile,
        DisplaySnapshot current,
        CancellationToken cancellationToken = default);

    Task<ApplyResult> ApplyAsync(
        StoredProfile profile,
        DisplaySnapshot current,
        CancellationToken cancellationToken = default);

    Task<ApplyResult> RestoreAsync(
        IReadOnlyList<ProfileDisplay> target,
        DisplaySnapshot current,
        CancellationToken cancellationToken = default);
}
