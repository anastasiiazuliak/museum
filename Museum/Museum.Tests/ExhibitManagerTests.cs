using Museum.Data.Exceptions;
using Museum.Data.Interfaces;
using Museum.Data.Managers;
using Museum.Data.Models;
using Museum.Data.Repositories;

namespace Museum.Tests;

public sealed class ExhibitManagerTests
{
    private readonly Hall _gallery = TestData.LegacyHalls()[0];

    [Fact]
    public async Task SavesAndEditsPaintingWithSameId()
    {
        // Arrange
        var repository = new InMemoryRepository<Exhibit, int>();
        var manager = await CreateManagerAsync(repository);
        ExhibitDraft draft = PaintingDraft();

        // Act
        Exhibit added = await manager.SaveAsync(draft, ExhibitKind.Painting, null);
        draft.Name = "  Морський пейзаж  ";
        Exhibit updated = await manager.SaveAsync(draft, ExhibitKind.Painting, added.Id);
        IEnumerable<Exhibit> stored = await manager.GetAllAsync();

        // Assert
        Painting painting = Assert.IsType<Painting>(updated);
        Assert.Equal(added.Id, updated.Id);
        Assert.Equal("Морський пейзаж", updated.Name);
        Assert.Equal(40.5, painting.Width);
        Assert.Same(updated, Assert.Single(stored));
    }

    [Fact]
    public async Task RejectsInvalidDraftBeforeWritingToRepository()
    {
        // Arrange
        var repository = new InMemoryRepository<Exhibit, int>();
        var manager = await CreateManagerAsync(repository);
        ExhibitDraft draft = PaintingDraft();
        draft.Condition = "11";

        // Act
        Exception? exception = await Record.ExceptionAsync(
            () => manager.SaveAsync(draft, ExhibitKind.Painting, null));
        IEnumerable<Exhibit> stored = await repository.GetAllAsync();

        // Assert
        var error = Assert.IsType<ExhibitValidationException>(exception);
        Assert.Contains("Стан", error.Message);
        Assert.Empty(stored);
    }

    [Fact]
    public async Task PlacesPaintingAtExactLightAndHumidityLimits()
    {
        // Arrange
        var repository = new InMemoryRepository<Exhibit, int>();
        var manager = await CreateManagerAsync(repository);
        Exhibit saved = await manager.SaveAsync(PaintingDraft(), ExhibitKind.Painting, null);
        var hall = new Hall { Name = "Галерея", LightLux = 120, Humidity = 60 };

        // Act
        DisplayCheck check = await manager.PlaceInHallAsync(saved.Id, hall);
        IEnumerable<Exhibit> stored = await repository.GetAllAsync();
        decimal totalInsuranceValue = await manager.GetTotalInsuranceValueAsync(hall.Name);

        // Assert
        Exhibit placed = Assert.Single(stored);
        Assert.True(check.CanDisplay);
        Assert.True(placed.IsOnDisplay);
        Assert.Equal(hall.Name, placed.CurrentHall);
        Assert.Equal(placed.CalculateInsuranceValue(), totalInsuranceValue);
    }

    [Fact]
    public async Task RejectsEditThatWouldMakeExistingPlacementInvalid()
    {
        // Arrange
        var repository = new InMemoryRepository<Exhibit, int>();
        var manager = await CreateManagerAsync(repository);
        ExhibitDraft draft = PaintingDraft();
        Exhibit saved = await manager.SaveAsync(draft, ExhibitKind.Painting, null);
        await manager.PlaceInHallAsync(saved.Id, _gallery);
        draft.MaxLightLux = "119";

        // Act
        Exception? exception = await Record.ExceptionAsync(
            () => manager.SaveAsync(draft, ExhibitKind.Painting, saved.Id));
        Exhibit? stored = await repository.GetByIdAsync(saved.Id);

        // Assert
        Assert.IsType<ExhibitValidationException>(exception);
        Painting unchanged = Assert.IsType<Painting>(stored);
        Assert.True(unchanged.IsOnDisplay);
        Assert.Equal(120, unchanged.MaxLightLux);
    }

    [Fact]
    public async Task FailedSaveLeavesPlacementUnchanged()
    {
        // Arrange
        var painting = (Painting)TestData.Read<Exhibit[]>("exhibits.json")[2];
        var repository = new FailingUpdateRepository(painting);
        var manager = await CreateManagerAsync(repository);

        // Act
        Exception? exception = await Record.ExceptionAsync(() => manager.PlaceInHallAsync(painting.Id, _gallery));

        // Assert
        Assert.IsType<IOException>(exception);
        Assert.False(painting.IsOnDisplay);
        Assert.Null(painting.CurrentHall);
    }

    [Fact]
    public async Task ReturnsExhibitToReserveThenDeletesIt()
    {
        // Arrange
        var repository = new InMemoryRepository<Exhibit, int>();
        var manager = await CreateManagerAsync(repository);
        Exhibit saved = await manager.SaveAsync(PaintingDraft(), ExhibitKind.Painting, null);
        await manager.PlaceInHallAsync(saved.Id, _gallery);

        // Act
        Exception? exception = await Record.ExceptionAsync(() => manager.RemoveFromHallAsync(saved.Id, " "));
        await manager.RemoveFromHallAsync(saved.Id, "  Реставрація  ");
        IEnumerable<Exhibit> reserve = await repository.GetAllAsync();
        bool removed = await manager.RemoveAsync(saved.Id);
        bool removedAgain = await manager.RemoveAsync(saved.Id);
        IEnumerable<Exhibit> remaining = await repository.GetAllAsync();

        // Assert
        Assert.IsType<ExhibitValidationException>(exception);
        Exhibit stored = Assert.Single(reserve);
        Assert.False(stored.IsOnDisplay);
        Assert.Null(stored.CurrentHall);
        Assert.Equal("Реставрація", stored.RemovalReason);
        Assert.True(removed);
        Assert.False(removedAgain);
        Assert.Empty(remaining);
    }

    private async Task<ExhibitManager> CreateManagerAsync(IRepository<Exhibit, int> repository)
    {
        var halls = new InMemoryRepository<Hall, Guid>();
        await halls.AddAsync(_gallery);
        return new ExhibitManager(repository, new HallManager(halls, repository));
    }

    private static ExhibitDraft PaintingDraft() => TestData.Read<ExhibitDraft>("painting-draft.json");

    private sealed class FailingUpdateRepository(Exhibit exhibit) : IRepository<Exhibit, int>
    {
        public Task<Exhibit?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
            => Task.FromResult<Exhibit?>(id == exhibit.Id ? exhibit : null);

        public Task UpdateAsync(Exhibit entity, CancellationToken cancellationToken = default)
            => Task.FromException(new IOException("Сховище недоступне."));

        public Task<IEnumerable<Exhibit>> GetAllAsync(CancellationToken cancellationToken = default)
            => Task.FromResult<IEnumerable<Exhibit>>([exhibit]);

        public Task AddAsync(Exhibit entity, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();

        public Task<bool> RemoveAsync(int id, CancellationToken cancellationToken = default)
            => throw new NotSupportedException();
    }
}
