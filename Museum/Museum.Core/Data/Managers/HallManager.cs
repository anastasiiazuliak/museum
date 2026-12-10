using System.Globalization;
using Museum.Data.Exceptions;
using Museum.Data.Interfaces;
using Museum.Data.Models;

namespace Museum.Data.Managers;

public sealed class HallManager(IRepository<Hall, Guid> repository, IRepository<Exhibit, int> exhibits)
{
    private readonly SemaphoreSlim _placementLock = new(1, 1);
    private IReadOnlyDictionary<string, Guid> _legacyIdsByName = new Dictionary<string, Guid>();

    public Task<IEnumerable<Hall>> GetAllAsync(CancellationToken cancellationToken = default)
        => repository.GetAllAsync(cancellationToken);

    public Task<Hall?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => repository.GetByIdAsync(id, cancellationToken);

    public Task<bool> RemoveAsync(Guid id, CancellationToken cancellationToken = default)
        => WithPlacementLockAsync(() => RemoveCoreAsync(id, cancellationToken), cancellationToken);

    private async Task<bool> RemoveCoreAsync(Guid id, CancellationToken cancellationToken)
    {
        if (await GetByIdAsync(id, cancellationToken).ConfigureAwait(false) is null)
            return false;

        IEnumerable<Exhibit> items = await exhibits.GetAllAsync(cancellationToken).ConfigureAwait(false);
        string[] displayed = items.Where(item => item.IsOnDisplay && GetHallId(item) == id)
            .Select(item => item.Name).ToArray();
        if (displayed.Length > 0)
        {
            string names = string.Join(", ", displayed.Take(3).Select(name => $"«{name}»"));
            string suffix = displayed.Length > 3 ? $" та ще {displayed.Length - 3}" : "";
            throw new HallValidationException($"Зала зайнята: {names}{suffix}. Перемістіть експонати або зніміть їх з показу.");
        }

        return await repository.RemoveAsync(id, cancellationToken).ConfigureAwait(false);
    }

    public Hall? Resolve(Exhibit exhibit, IEnumerable<Hall> halls)
    {
        Guid id = GetHallId(exhibit);
        return id == Guid.Empty ? null : halls.FirstOrDefault(hall => hall.Id == id);
    }

    public async Task RestoreLegacyHallsAsync(IEnumerable<Hall> legacyHalls, CancellationToken cancellationToken = default)
    {
        var legacy = legacyHalls.ToList();
        _legacyIdsByName = legacy.ToDictionary(hall => hall.Name, hall => hall.Id);
        var referencedIds = (await exhibits.GetAllAsync(cancellationToken).ConfigureAwait(false))
            .Where(exhibit => exhibit.IsOnDisplay).Select(GetHallId).ToHashSet();
        IEnumerable<Hall> stored = await GetAllAsync(cancellationToken).ConfigureAwait(false);
        foreach (Hall hall in legacy.Where(hall => referencedIds.Contains(hall.Id) &&
                     stored.All(item => item.Id != hall.Id && !string.Equals(item.Name, hall.Name, StringComparison.OrdinalIgnoreCase))))
        {
            await repository.AddAsync(hall, cancellationToken).ConfigureAwait(false);
        }
    }

    private Guid GetHallId(Exhibit exhibit)
    {
        if (exhibit.CurrentHallId != Guid.Empty)
            return exhibit.CurrentHallId;

        return exhibit.CurrentHall is string name && _legacyIdsByName.TryGetValue(name, out Guid id) ? id : Guid.Empty;
    }

    internal async Task<T> WithPlacementLockAsync<T>(Func<Task<T>> action, CancellationToken cancellationToken)
    {
        await _placementLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            return await action().ConfigureAwait(false);
        }
        finally
        {
            _placementLock.Release();
        }
    }

    public Task<Hall> SaveAsync(HallDraft draft, Guid? id, CancellationToken cancellationToken = default)
        => WithPlacementLockAsync(() => SaveCoreAsync(draft, id, cancellationToken), cancellationToken);

    private async Task<Hall> SaveCoreAsync(HallDraft draft, Guid? id, CancellationToken cancellationToken)
    {
        IEnumerable<Hall> halls = await GetAllAsync(cancellationToken).ConfigureAwait(false);
        if (id is Guid existingId && halls.All(hall => hall.Id != existingId))
            throw new HallValidationException("Залу не знайдено.");

        string name = draft.Name?.Trim() ?? "";
        if (name.Length is < 1 or > 120)
            throw new HallValidationException("Назва зали має містити від 1 до 120 символів.");

        if (halls.Any(hall => hall.Id != id && string.Equals(hall.Name, name, StringComparison.OrdinalIgnoreCase)))
            throw new HallValidationException("Зала з такою назвою вже є.");

        if (!decimal.TryParse(draft.MaxWeightKg?.Trim().Replace(',', '.'), NumberStyles.Float,
                CultureInfo.InvariantCulture, out decimal weight) || weight <= 0 || weight > 1_000_000)
        {
            throw new HallValidationException("Ліміт ваги має бути більшим за 0 і не перевищувати 1 000 000 кг.");
        }

        Hall hall = new()
        {
            Id = id ?? Guid.NewGuid(),
            Name = name,
            LightLux = ReadInteger(draft.LightLux, "Освітлення", 100_000),
            Humidity = ReadInteger(draft.Humidity, "Вологість", 100),
            MaxWeightKg = (double)weight,
            HasGlassCase = draft.HasGlassCase
        };

        if (id is null)
        {
            await repository.AddAsync(hall, cancellationToken).ConfigureAwait(false);
            return hall;
        }

        IEnumerable<Exhibit> currentExhibits = await exhibits.GetAllAsync(cancellationToken).ConfigureAwait(false);
        foreach (Exhibit exhibit in currentExhibits.Where(item => item.IsOnDisplay && GetHallId(item) == id))
        {
            DisplayCheck check = exhibit.CanBeDisplayedIn(hall);
            if (!check.CanDisplay)
                throw new HallValidationException($"Експонат «{exhibit.Name}» потребує інших умов: {check.Reason}.");
        }

        await repository.UpdateAsync(hall, cancellationToken).ConfigureAwait(false);
        return hall;
    }

    private static int ReadInteger(string input, string label, int max)
    {
        if (!int.TryParse(input, out int value) || value < 0 || value > max)
            throw new HallValidationException($"«{label}» має бути цілим числом від 0 до {max}.");

        return value;
    }
}
