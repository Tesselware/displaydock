using DisplayDock.Core.Models;

namespace DisplayDock.Core.Contracts;

public interface IDisplayProbe
{
    Task<DisplaySnapshot> ScanAsync(CancellationToken cancellationToken = default);
}

public interface IProfileStore
{
    Task<IReadOnlyList<ProfileSummary>> LoadAsync(CancellationToken cancellationToken = default);
}

public interface ISettingsStore
{
    Task<AppSettings> LoadAsync(CancellationToken cancellationToken = default);
    Task SaveAsync(AppSettings settings, CancellationToken cancellationToken = default);
}
