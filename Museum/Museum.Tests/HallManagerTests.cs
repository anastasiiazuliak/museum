using Museum.Data.Exceptions;
using Museum.Data.Interfaces;
using Museum.Data.Managers;
using Museum.Data.Models;
using Museum.Data.Repositories;

namespace Museum.Tests;

public sealed class HallManagerTests
{
    private readonly InMemoryRepository<Hall, Guid> _halls = new();
    private readonly InMemoryRepository<Exhibit, int> _exhibits = new();

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task RemovesHallOnlyAfterExhibitsAreTakenOffDisplay(bool legacyPlacement)
    {
        // Arrange
        var manager = new HallManager(_halls, _exhibits);
        var exhibits = new ExhibitManager(_exhibits, manager);
        Hall[] legacyHalls = TestData.LegacyHalls();
        Hall hall = legacyHalls[0];
        await _halls.AddAsync(hall);
        await manager.RestoreLegacyHallsAsync(legacyHalls);
        Exhibit[] samples = TestData.Read<Exhibit[]>("exhibits.json");
        Exhibit exhibit = legacyPlacement ? samples[0] : samples.OfType<Artifact>().First();
        if (!legacyPlacement)
            exhibit.PlaceIn(hall);
        await _exhibits.AddAsync(exhibit);

        // Act
        Exception? blocked = await Record.ExceptionAsync(() => manager.RemoveAsync(hall.Id));
        Hall? occupiedHall = await manager.GetByIdAsync(hall.Id);
        await exhibits.RemoveFromHallAsync(exhibit.Id, "Реставрація");
        bool removed = await manager.RemoveAsync(hall.Id);
        bool removedAgain = await manager.RemoveAsync(hall.Id);
        Hall? removedHall = await manager.GetByIdAsync(hall.Id);
        Exhibit? storedExhibit = await _exhibits.GetByIdAsync(exhibit.Id);

        // Assert
        var error = Assert.IsType<HallValidationException>(blocked);
        Assert.Contains(exhibit.Name, error.Message);
        Assert.Same(hall, occupiedHall);
        Assert.True(removed);
        Assert.False(removedAgain);
        Assert.Null(removedHall);
        Assert.NotNull(storedExhibit);
        Assert.False(storedExhibit.IsOnDisplay);
        Assert.Equal(Guid.Empty, storedExhibit.CurrentHallId);
    }

    [Fact]
    public async Task RejectsDuplicateNameAndInvalidHumidity()
    {
        // Arrange
        var manager = new HallManager(_halls, _exhibits);
        Hall original = TestData.LegacyHalls()[0];
        await _halls.AddAsync(original);
        HallDraft duplicate = HallDraft.FromHall(original);
        duplicate.Name = "  ГОЛОВНА ГАЛЕРЕЯ ";
        HallDraft invalid = HallDraft.FromHall(original);
        invalid.Name = "Нова зала";
        invalid.Humidity = "101";

        // Act
        Exception? duplicateError = await Record.ExceptionAsync(() => manager.SaveAsync(duplicate, null));
        Exception? humidityError = await Record.ExceptionAsync(() => manager.SaveAsync(invalid, null));
        IEnumerable<Hall> stored = await manager.GetAllAsync();

        // Assert
        Assert.IsType<HallValidationException>(duplicateError);
        Assert.IsType<HallValidationException>(humidityError);
        Assert.Same(original, Assert.Single(stored));
    }

    [Fact]
    public async Task RenamesHallWithoutChangingExhibitsStoredWithLegacyName()
    {
        // Arrange
        var manager = new HallManager(_halls, _exhibits);
        var exhibits = new ExhibitManager(_exhibits, manager);
        Hall[] legacy = TestData.LegacyHalls();
        Hall original = legacy[0];
        Exhibit oldPainting = TestData.Read<Exhibit[]>("exhibits.json")[0];
        HallDraft draft = HallDraft.FromHall(original);
        draft.Name = "Велика галерея";
        draft.Humidity = "60";

        // Act
        await manager.RestoreLegacyHallsAsync(legacy);
        IEnumerable<Hall> emptyCatalog = await manager.GetAllAsync();
        await _exhibits.AddAsync(oldPainting);
        await manager.RestoreLegacyHallsAsync(legacy);
        IEnumerable<Hall> restoredHalls = await manager.GetAllAsync();
        Hall saved = await manager.SaveAsync(draft, original.Id);
        Hall importedNameReuse = await manager.SaveAsync(HallDraft.FromHall(original), null);
        IEnumerable<Hall> savedHalls = await manager.GetAllAsync();
        Hall? resolvedHall = manager.Resolve(oldPainting, savedHalls);
        decimal renamedHallInsurance = await exhibits.GetTotalInsuranceValueAsync(saved.Name);
        decimal reusedNameInsurance = await exhibits.GetTotalInsuranceValueAsync(importedNameReuse.Name);

        // Assert
        Assert.Empty(emptyCatalog);
        Assert.Equal(original.Id, Assert.Single(restoredHalls).Id);
        Assert.Equal(original.Id, saved.Id);
        Assert.NotEqual(saved.Id, importedNameReuse.Id);
        Assert.Equal(Guid.Empty, oldPainting.CurrentHallId);
        Assert.Equal(saved.Id, resolvedHall?.Id);
        Assert.Equal("Велика галерея", resolvedHall?.Name);
        Assert.Equal(oldPainting.CalculateInsuranceValue(), renamedHallInsurance);
        Assert.Equal(0, reusedNameInsurance);
    }

    [Fact]
    public async Task RejectsIncompatibleChangesAndUsesUpdatedHallForLaterPlacement()
    {
        // Arrange
        var manager = new HallManager(_halls, _exhibits);
        var exhibits = new ExhibitManager(_exhibits, manager);
        Hall original = TestData.LegacyHalls()[0];
        await _halls.AddAsync(original);
        Exhibit artifact = TestData.Read<Exhibit[]>("exhibits.json").OfType<Artifact>().First();
        await _exhibits.AddAsync(artifact);
        DisplayCheck initialPlacement = await exhibits.PlaceInHallAsync(artifact.Id, original);

        HallDraft draft = HallDraft.FromHall(original);
        draft.HasGlassCase = false;
        // Act
        Exception? exception = await Record.ExceptionAsync(() => manager.SaveAsync(draft, original.Id));
        Hall? storedAfterRejectedEdit = await _halls.GetByIdAsync(original.Id);
        await exhibits.RemoveFromHallAsync(artifact.Id, "Реставрація");
        await manager.SaveAsync(draft, original.Id);
        DisplayCheck newPlacement = await exhibits.PlaceInHallAsync(artifact.Id, original);
        Exhibit? storedExhibit = await _exhibits.GetByIdAsync(artifact.Id);

        // Assert
        Assert.True(initialPlacement.CanDisplay);
        var error = Assert.IsType<HallValidationException>(exception);
        Assert.Contains(artifact.Name, error.Message);
        Assert.NotNull(storedAfterRejectedEdit);
        Assert.True(storedAfterRejectedEdit.HasGlassCase);
        Assert.False(newPlacement.CanDisplay);
        Assert.NotNull(storedExhibit);
        Assert.Equal(Guid.Empty, storedExhibit.CurrentHallId);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ReloadsCustomHallAndPlacementAfterRename(bool xml)
    {
        // Arrange
        string directory = Path.Combine(Path.GetTempPath(), $"museum-halls-tests-{Guid.NewGuid():N}");
        string extension = xml ? ".xml" : ".json";
        try
        {
            string hallPath = Path.Combine(directory, "halls" + extension);
            string exhibitPath = Path.Combine(directory, "exhibits" + extension);
            IRepository<Hall, Guid> hallRepository = Open<Hall, Guid>(hallPath, xml);
            IRepository<Exhibit, int> exhibitRepository = Open<Exhibit, int>(exhibitPath, xml);
            var manager = new HallManager(hallRepository, exhibitRepository);
            var exhibits = new ExhibitManager(exhibitRepository, manager);

            HallDraft draft = TestData.Read<HallDraft>("hall-draft.json");
            Hall added = await manager.SaveAsync(draft, null);
            Exhibit sculpture = TestData.Read<Exhibit>("marble-sculpture.json");
            await exhibits.AddAsync(sculpture);
            DisplayCheck placement = await exhibits.PlaceInHallAsync(sculpture.Id, added);
            draft.Name = "Зала мармуру";

            // Act
            await manager.SaveAsync(draft, added.Id);
            IRepository<Exhibit, int> reopenedExhibits = Open<Exhibit, int>(exhibitPath, xml);
            var reopenedManager = new HallManager(Open<Hall, Guid>(hallPath, xml), reopenedExhibits);
            IEnumerable<Hall> reopenedHalls = await reopenedManager.GetAllAsync();
            IEnumerable<Exhibit> reopenedItems = await reopenedExhibits.GetAllAsync();

            // Assert
            Assert.True(placement.CanDisplay);
            Exhibit placed = Assert.Single(reopenedItems);
            Assert.Equal(added.Id, placed.CurrentHallId);
            Hall reopened = Assert.Single(reopenedHalls);
            Assert.Equal(added.Id, reopened.Id);
            Assert.Equal("Зала мармуру", reopened.Name);
            Assert.Equal(250.5, reopened.MaxWeightKg);
            Assert.Same(reopened, reopenedManager.Resolve(placed, reopenedHalls));
        }
        finally
        {
            if (Directory.Exists(directory))
                Directory.Delete(directory, recursive: true);
        }
    }

    private static IRepository<TEntity, TId> Open<TEntity, TId>(string path, bool xml)
        where TEntity : class, IEntity<TId> where TId : notnull
        => xml ? new XmlRepository<TEntity, TId>(path) : new JsonRepository<TEntity, TId>(path);
}
