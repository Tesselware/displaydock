using System.Text.Json;
using DisplayDock.Core.Contracts;
using DisplayDock.Core.Models;
using DisplayDock.Core.Services;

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
        var stored = await LoadStoredAsync(cancellationToken).ConfigureAwait(false);
        return stored.Select(ProfileMapper.ToSummary).ToArray();
    }

    public async Task<StoredProfile?> LoadDetailsAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var stored = await LoadStoredAsync(cancellationToken).ConfigureAwait(false);
        return stored.FirstOrDefault(profile => profile.Id == id);
    }

    public async Task SaveAsync(StoredProfile profile, CancellationToken cancellationToken = default)
    {
        var stored = (await LoadStoredAsync(cancellationToken).ConfigureAwait(false)).ToList();
        var index = stored.FindIndex(item => item.Id == profile.Id);
        if (index >= 0)
        {
            stored[index] = profile;
        }
        else
        {
            stored.Add(profile);
        }

        await SaveInternalAsync(stored, cancellationToken).ConfigureAwait(false);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var stored = (await LoadStoredAsync(cancellationToken).ConfigureAwait(false))
            .Where(profile => profile.Id != id)
            .ToArray();
        await SaveInternalAsync(stored, cancellationToken).ConfigureAwait(false);
    }

    private async Task<IReadOnlyList<StoredProfile>> LoadStoredAsync(CancellationToken cancellationToken)
    {
        if (!File.Exists(_filePath))
        {
            var seed = CreateSeedProfiles();
            await SaveInternalAsync(seed, cancellationToken).ConfigureAwait(false);
            return seed;
        }

        var json = await File.ReadAllTextAsync(_filePath, cancellationToken).ConfigureAwait(false);
        var stored = JsonSerializer.Deserialize<List<StoredProfile>>(json, SerializerOptions);

        if (stored is null)
        {
            throw new InvalidDataException("Файл профилей пуст.");
        }

        var legacyRecords = JsonSerializer.Deserialize<List<JsonElement>>(json, SerializerOptions) ?? new List<JsonElement>();
        var upgraded = stored
            .Select((profile, index) => profile.Displays is { Count: > 0 }
                ? profile
                : UpgradeLegacyProfile(profile, index < legacyRecords.Count ? legacyRecords[index] : default))
            .ToArray();

        var requiresMigration = stored.Select((profile, index) =>
            profile.Displays is null || profile.Displays.Count == 0).Any(value => value);
        if (requiresMigration)
        {
            await SaveInternalAsync(upgraded, cancellationToken).ConfigureAwait(false);
        }

        return upgraded;
    }

    private async Task SaveInternalAsync(IReadOnlyList<StoredProfile> profiles, CancellationToken cancellationToken)
    {
        var directory = Path.GetDirectoryName(_filePath)
            ?? throw new InvalidOperationException("Не удалось определить каталог локальных данных.");
        Directory.CreateDirectory(directory);

        var tempPath = $"{_filePath}.{Guid.NewGuid():N}.tmp";
        try
        {
            await using (var stream = File.Create(tempPath))
            {
                await JsonSerializer.SerializeAsync(stream, profiles, SerializerOptions, cancellationToken).ConfigureAwait(false);
            }

            File.Move(tempPath, _filePath, overwrite: true);
        }
        finally
        {
            if (File.Exists(tempPath))
            {
                File.Delete(tempPath);
            }
        }
    }

    private static IReadOnlyList<StoredProfile> CreateSeedProfiles()
    {
        var now = DateTimeOffset.Now;
        return new[]
        {
            new StoredProfile(
                Guid.Parse("2e9b91d7-7e6a-4a14-8cf4-8fbb5f7df1d0"),
                "Рабочий стол",
                "Домашний офис",
                "Совместим",
                now.AddMinutes(-42),
                now.AddDays(-7),
                now.AddMinutes(-42),
                new[]
                {
                    new ProfileDisplay("\\\\.\\DISPLAY1", "Главный монитор", 1920, 1080, 0, 0, 0, 60, true),
                    new ProfileDisplay("\\\\.\\DISPLAY2", "Монитор 2", 1920, 1080, 1920, 0, 0, 60, false)
                },
                true),
            new StoredProfile(
                Guid.Parse("ca7e6870-988e-4e31-bd6e-2c7afc39d99d"),
                "Презентация",
                "Переговорная",
                "Требует проверки",
                now.AddDays(-1),
                now.AddDays(-10),
                now.AddDays(-1),
                new[]
                {
                    new ProfileDisplay("\\\\.\\DISPLAY1", "Главный монитор", 1920, 1080, 0, 0, 0, 60, true)
                })
        };
    }

    private static StoredProfile UpgradeLegacyProfile(StoredProfile profile, JsonElement legacy)
    {
        var count = legacy.TryGetProperty("displayCount", out var countElement) && countElement.TryGetInt32(out var parsedCount)
            ? Math.Max(1, parsedCount)
            : 1;
        var labels = legacy.TryGetProperty("displayLabels", out var labelsElement) && labelsElement.ValueKind == JsonValueKind.Array
            ? labelsElement.EnumerateArray().Select(item => item.GetString() ?? "Монитор").ToArray()
            : Array.Empty<string>();
        var now = DateTimeOffset.Now;
        var displays = Enumerable.Range(0, count)
            .Select(index => new ProfileDisplay(
                $"\\\\.\\DISPLAY{index + 1}",
                index < labels.Length ? labels[index] : index == 0 ? "Главный монитор" : $"Монитор {index + 1}",
                1920,
                1080,
                index * 1920,
                0,
                0,
                60,
                index == 0))
            .ToArray();

        return profile with
        {
            Displays = displays,
            CreatedAt = profile.CreatedAt == DateTimeOffset.MinValue ? now : profile.CreatedAt,
            UpdatedAt = profile.UpdatedAt == DateTimeOffset.MinValue ? now : profile.UpdatedAt
        };
    }
}
