 using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Museum.Data.Exceptions;
using Museum.Data.Interfaces;
using Museum.Data.Models;

namespace Museum.Data.Managers
{
    public sealed class ExhibitManager
    {
        private readonly IRepository<Exhibit, int> _repository;
        private readonly HallManager _halls;

        public ExhibitManager(IRepository<Exhibit, int> repository, HallManager halls)
        {
            _repository = repository ?? throw new ArgumentNullException(nameof(repository));
            _halls = halls ?? throw new ArgumentNullException(nameof(halls));
        }

        public Task AddAsync(Exhibit exhibit, CancellationToken cancellationToken = default)
            => _repository.AddAsync(exhibit, cancellationToken);

        public Task UpdateAsync(Exhibit exhibit, CancellationToken cancellationToken = default)
            => _repository.UpdateAsync(exhibit, cancellationToken);

        public Task<bool> RemoveAsync(int id, CancellationToken cancellationToken = default)
            => _repository.RemoveAsync(id, cancellationToken);

        public Task<Exhibit> SaveAsync(ExhibitDraft draft, ExhibitKind kind, int? id,
            CancellationToken cancellationToken = default)
            => _halls.WithPlacementLockAsync(() => SaveCoreAsync(draft, kind, id, cancellationToken), cancellationToken);

        private async Task<Exhibit> SaveCoreAsync(ExhibitDraft draft, ExhibitKind kind, int? id,
            CancellationToken cancellationToken = default)
        {
            Exhibit? existing = id is int exhibitId
                ? await GetRequiredExhibitAsync(exhibitId, cancellationToken).ConfigureAwait(false)
                : null;
            Exhibit exhibit = ExhibitFactory.Create(draft, kind, existing);

            if (exhibit.IsOnDisplay &&
                _halls.Resolve(exhibit, await _halls.GetAllAsync(cancellationToken).ConfigureAwait(false)) is Hall hall)
            {
                DisplayCheck check = exhibit.CanBeDisplayedIn(hall);
                if (!check.CanDisplay)
                    throw new ExhibitValidationException($"Зніміть експонат з показу перед цією зміною: {check.Reason}.");
            }

            if (existing is null)
                await _repository.AddAsync(exhibit, cancellationToken).ConfigureAwait(false);
            else
                await _repository.UpdateAsync(exhibit, cancellationToken).ConfigureAwait(false);

            return exhibit;
        }

        public async Task<IDisplayable?> FindByIdAsync(int id, CancellationToken cancellationToken = default)
            => await _repository.GetByIdAsync(id, cancellationToken).ConfigureAwait(false);

        public Task<IEnumerable<Exhibit>> GetAllAsync(CancellationToken cancellationToken = default)
            => _repository.GetAllAsync(cancellationToken);

        public async Task<IEnumerable<IDisplayable>> SortByAsync<TKey>(Func<IDisplayable, TKey> keySelector, bool descending = false, CancellationToken cancellationToken = default)
        {
            IEnumerable<Exhibit> items = await _repository.GetAllAsync(cancellationToken).ConfigureAwait(false);
            return descending
                ? items.OrderByDescending(e => keySelector(e))
                : items.OrderBy(e => keySelector(e));
        }

        public async Task<IEnumerable<IDisplayable>> FilterAsync(Func<IDisplayable, bool> predicate, CancellationToken cancellationToken = default)
        {
            IEnumerable<Exhibit> items = await _repository.GetAllAsync(cancellationToken).ConfigureAwait(false);
            return items.Where(e => predicate(e));
        }

        public Task<IEnumerable<IDisplayable>> FilterByMinConditionAsync(int minCondition, CancellationToken cancellationToken = default)
            => FilterAsync(e => e.Condition >= minCondition, cancellationToken);

        public Task<DisplayCheck> PlaceInHallAsync(int exhibitId, Hall hall, CancellationToken cancellationToken = default)
            => _halls.WithPlacementLockAsync(() => PlaceInHallCoreAsync(exhibitId, hall, cancellationToken), cancellationToken);

        private async Task<DisplayCheck> PlaceInHallCoreAsync(int exhibitId, Hall hall, CancellationToken cancellationToken)
        {
            if (hall.Id != Guid.Empty)
                hall = await _halls.GetByIdAsync(hall.Id, cancellationToken).ConfigureAwait(false)
                    ?? throw new ExhibitValidationException("Залу не знайдено.");

            Exhibit? exhibit = await _repository.GetByIdAsync(exhibitId, cancellationToken).ConfigureAwait(false);
            if (exhibit is null)
                return new DisplayCheck(false, $"експонат з Id={exhibitId} не знайдено");

            DisplayCheck check = exhibit.CanBeDisplayedIn(hall);
            if (check.CanDisplay)
            {
                Exhibit updated = exhibit.Copy();
                updated.PlaceIn(hall);
                await _repository.UpdateAsync(updated, cancellationToken).ConfigureAwait(false);
            }

            return check;
        }

        public async Task RemoveFromHallAsync(int id, string reason, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(reason))
                throw new ExhibitValidationException("Укажіть причину зняття з показу.");

            Exhibit exhibit = await GetRequiredExhibitAsync(id, cancellationToken).ConfigureAwait(false);
            if (!exhibit.IsOnDisplay)
                throw new ExhibitValidationException("Експонат уже перебуває у фондах.");

            Exhibit updated = exhibit.Copy();
            updated.RemoveFromDisplay(reason.Trim());
            await _repository.UpdateAsync(updated, cancellationToken).ConfigureAwait(false);
        }

        private async Task<Exhibit> GetRequiredExhibitAsync(int id, CancellationToken cancellationToken)
            => await _repository.GetByIdAsync(id, cancellationToken).ConfigureAwait(false)
                ?? throw new ExhibitValidationException("Експонат уже відсутній у каталозі.");

        public async Task<IEnumerable<(IDisplayable Exhibit, DisplayCheck Check)>> GetPlacementReportAsync(Hall hall, CancellationToken cancellationToken = default)
        {
            IEnumerable<Exhibit> items = await _repository.GetAllAsync(cancellationToken).ConfigureAwait(false);
            return items.Select(e => ((IDisplayable)e, e.CanBeDisplayedIn(hall))).ToList();
        }

        public async Task<decimal> GetTotalInsuranceValueAsync(string hallName, CancellationToken cancellationToken = default)
        {
            IEnumerable<Exhibit> items = await _repository.GetAllAsync(cancellationToken).ConfigureAwait(false);
            IEnumerable<Hall> halls = await _halls.GetAllAsync(cancellationToken).ConfigureAwait(false);
            return items
                .Where(e => e.IsOnDisplay && (_halls.Resolve(e, halls)?.Name ?? e.CurrentHall) == hallName)
                .Sum(e => e.CalculateInsuranceValue());
        }
    }
}
