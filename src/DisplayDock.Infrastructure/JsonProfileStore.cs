using System.Text.Json;
using DisplayDock.Core.Contracts;
using DisplayDock.Core.Models;

namespace DisplayDock.Infrastructure;

public sealed class JsonProfileStore : IProfileStore
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true
    };

    private readonly string _filePath;

    public JsonProfileStore(string? storageRoot = null)
    {
        var root = storageRoot ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Tesselware Labs",
            "DisplayDock");

        _filePath = Path.Combine(root, "profiles.json");
    }

    public async Task<IReadOnlyList<ProfileSummary>> LoadAsync(CancellationToken cancellationToken = default)
    {
        if (!File.Exists(_filePath))
        {
            var seed = CreateSeedProfiles();
            await SaveInternalAsync(seed, cancellationToken).ConfigureAwait(false);
            return seed.Select(ToSummary).ToArray();
        }

        await using var stream = File.OpenRead(_filePath);
        var stored = await JsonSerializer.DeserializeAsync<List<StoredProfile>>(stream, SerializerOptions, cancellationToken)
            .ConfigureAwait(false);

        if (stored is null)
        {
            throw new InvalidDataException("Файл профилей пуст.");
        }

        return stored.Select(ToSummary).ToArray();
    }

    private async Task SaveInternalAsync(IReadOnlyList<StoredProfile> profiles, CancellationToken cancellationToken)
    {
        var directory = Path.GetDirectoryName(_filePath)
            ?? throw new InvalidOperationException("Не удалось определить каталог локальных данных.");

        Directory.CreateDirectory(directory);
        await using var stream = File.Create(_filePath);
        await JsonSerializer.SerializeAsync(stream, profiles, SerializerOptions, cancellationToken).ConfigureAwait(false);
    }

    private static ProfileSummary ToSummary(StoredProfile profile)
    {
        return new ProfileSummary(
            profile.Id,
            profile.Name,
            profile.Workspace,
            profile.DisplayCount,
            profile.Compatibility,
            profile.LastApplied,
            profile.DisplayLabels);
    }

    private static IReadOnlyList<StoredProfile> CreateSeedProfiles()
    {
        return new[]
        {
            new StoredProfile(
                Guid.Parse("2e9b91d7-7e6a-4a14-8cf4-8fbb5f7df1d0"),
                "Рабочий стол",
                "Домашний офис",
                2,
                "Совместим",
                DateTimeOffset.Now.AddMinutes(-42),
                new[] { "Главный монитор", "Монитор 2" }),
            new StoredProfile(
                Guid.Parse("ca7e6870-988e-4e31-bd6e-2c7afc39d99d"),
                "Презентация",
                "Переговорная",
                1,
                "Требует проверки",
                DateTimeOffset.Now.AddDays(-1),
                new[] { "Главный монитор" })
        };
    }
}
