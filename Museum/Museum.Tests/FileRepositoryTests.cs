using Museum.Data.Interfaces;
using Museum.Data.Models;
using Museum.Data.Repositories;

namespace Museum.Tests;

public sealed class FileRepositoryTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), $"museum-tests-{Guid.NewGuid():N}");

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task RoundTripKeepsExhibitTypesAndPlacement(bool useXml)
    {
        // Arrange
        string path = GetPath(useXml);
        IRepository<Exhibit, int> repository = Open(path, useXml);
        Hall gallery = TestData.LegacyHalls()[0];
        Exhibit[] exhibits = TestData.Read<Exhibit[]>("exhibits.json");

        // Act
        foreach (Exhibit exhibit in exhibits)
            await repository.AddAsync(exhibit);
        Exhibit[] reloaded = (await Open(path, useXml).GetAllAsync()).ToArray();

        // Assert
        Assert.Equal(7, reloaded.Length);
        Assert.Contains(reloaded, exhibit => exhibit is Painting { Author: "Вінсент ван Гог" });
        Assert.Contains(reloaded, exhibit => exhibit is Sculpture { Weight: 500 });
        Assert.Contains(reloaded, exhibit => exhibit is Artifact { Civilization: "Давня Греція" });
        Assert.Equal(2, reloaded.Count(exhibit => exhibit.IsOnDisplay && exhibit.CurrentHall == gallery.Name));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task EmptyFileCollectionStaysEmptyAfterReopening(bool useXml)
    {
        // Arrange
        string path = GetPath(useXml);
        IRepository<Exhibit, int> repository = Open(path, useXml);
        Exhibit exhibit = TestData.Read<Exhibit[]>("exhibits.json").OfType<Artifact>().First();
        await repository.AddAsync(exhibit);

        // Act
        bool removed = await repository.RemoveAsync(exhibit.Id);
        IEnumerable<Exhibit> remaining = await Open(path, useXml).GetAllAsync();

        // Assert
        Assert.True(removed);
        Assert.Empty(remaining);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void InvalidFileIsReportedAndPreserved(bool useXml)
    {
        // Arrange
        Directory.CreateDirectory(_directory);
        string path = GetPath(useXml);
        File.WriteAllText(path, "invalid");

        // Act
        Exception? exception = Record.Exception(() => { Open(path, useXml); });
        string content = File.ReadAllText(path);

        // Assert
        var error = Assert.IsType<IOException>(exception);
        Assert.Contains(path, error.Message);
        Assert.Equal("invalid", content);
    }

    private string GetPath(bool useXml) => Path.Combine(_directory, useXml ? "exhibits.xml" : "exhibits.json");

    private static IRepository<Exhibit, int> Open(string path, bool useXml)
        => useXml ? new XmlRepository<Exhibit, int>(path) : new JsonRepository<Exhibit, int>(path);

    public void Dispose()
    {
        if (Directory.Exists(_directory))
            Directory.Delete(_directory, recursive: true);
    }
}
