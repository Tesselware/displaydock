using DisplayDock.Core.Models;
using DisplayDock.Infrastructure;

namespace DisplayDock.Tests;

public sealed class JsonStoreTests
{
    [Fact]
    public async Task ProfileStore_SeedsLocalProfilesWhenFileIsMissing()
    {
        var root = CreateTempDirectory();
        try
        {
            var store = new JsonProfileStore(root);

            var profiles = await store.LoadAsync();

            Assert.Equal(2, profiles.Count);
            Assert.Contains(profiles, profile => profile.Name == "Рабочий стол");
            Assert.True(Directory.EnumerateFiles(root, "profiles.json").Any());
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task SettingsStore_ReturnsDefaultsAndPersistsTheme()
    {
        var root = CreateTempDirectory();
        try
        {
            var store = new JsonSettingsStore(root);

            var defaults = await store.LoadAsync();
            await store.SaveAsync(new AppSettings(false, "Настройки"));
            var persisted = await store.LoadAsync();

            Assert.True(defaults.IsDarkTheme);
            Assert.False(persisted.IsDarkTheme);
            Assert.Equal("Настройки", persisted.LastSection);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task ProfileStore_DoesNotReplaceCorruptFile()
    {
        var root = CreateTempDirectory();
        try
        {
            var filePath = Path.Combine(root, "profiles.json");
            await File.WriteAllTextAsync(filePath, "{ broken json");
            var store = new JsonProfileStore(root);

            await Assert.ThrowsAsync<System.Text.Json.JsonException>(() => store.LoadAsync());

            Assert.Equal("{ broken json", await File.ReadAllTextAsync(filePath));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    private static string CreateTempDirectory()
    {
        return Directory.CreateTempSubdirectory("displaydock-tests-").FullName;
    }
}
