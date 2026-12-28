using DisplayDock.Core.Models;
using DisplayDock.Infrastructure;

namespace DisplayDock.Tests;

public sealed class HistoryStoreTests
{
    [Fact]
    public async Task HistoryStore_PersistsMostRecentEntries()
    {
        var root = Directory.CreateTempSubdirectory("displaydock-history-").FullName;
        try
        {
            var store = new JsonHistoryStore(root);
            var entry = new ApplyHistoryEntry(
                Guid.NewGuid(),
                DateTimeOffset.UtcNow,
                "Рабочий стол",
                ApplyOutcome.Applied,
                "Applied",
                Array.Empty<ProfileDisplay>(),
                Array.Empty<ProfileDisplay>());

            await store.SaveAsync(new[] { entry });
            var result = await store.LoadAsync();

            var loaded = Assert.Single(result);
            Assert.Equal(entry.Id, loaded.Id);
            Assert.Equal(ApplyOutcome.Applied, loaded.Outcome);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }
}
