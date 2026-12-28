using System.Text.Json;
using DisplayDock.Core.Contracts;
using DisplayDock.Core.Models;

namespace DisplayDock.Infrastructure;

public sealed class JsonHistoryStore : IHistoryStore
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true
    };

    private readonly string _filePath;

    public JsonHistoryStore(string? storageRoot = null)
    {
        var root = storageRoot ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Tesselware Labs",
            "DisplayDock");

        _filePath = Path.Combine(root, "history.json");
    }

    public async Task<IReadOnlyList<ApplyHistoryEntry>> LoadAsync(CancellationToken cancellationToken = default)
    {
        if (!File.Exists(_filePath))
        {
            return Array.Empty<ApplyHistoryEntry>();
        }

        await using var stream = File.OpenRead(_filePath);
        var history = await JsonSerializer.DeserializeAsync<List<ApplyHistoryEntry>>(stream, SerializerOptions, cancellationToken)
            .ConfigureAwait(false);
        return history is null ? Array.Empty<ApplyHistoryEntry>() : history;
    }

    public async Task SaveAsync(IReadOnlyList<ApplyHistoryEntry> history, CancellationToken cancellationToken = default)
    {
        var directory = Path.GetDirectoryName(_filePath)
            ?? throw new InvalidOperationException("Не удалось определить каталог локальных данных.");
        Directory.CreateDirectory(directory);
        var tempPath = $"{_filePath}.{Guid.NewGuid():N}.tmp";
        try
        {
            await using (var stream = File.Create(tempPath))
            {
                await JsonSerializer.SerializeAsync(stream, history.Take(100).ToArray(), SerializerOptions, cancellationToken)
                    .ConfigureAwait(false);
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
}
