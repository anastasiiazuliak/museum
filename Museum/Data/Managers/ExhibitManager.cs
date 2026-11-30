using System;
using System.Collections.Generic;
using System.Linq;
using Museum.Data.Interfaces;
using Museum.Data.Models;

namespace Museum.Data.Managers
{
    internal class ExhibitManager
    {
        private readonly IRepository<Exhibit, int> _repository;

        public ExhibitManager(IRepository<Exhibit, int> repository)
        {
            _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        }

        public void Add(Exhibit exhibit) => _repository.Add(exhibit);
        public void Update(Exhibit exhibit) => _repository.Update(exhibit);

        public IDisplayable? FindById(int id) => _repository.GetById(id);

        public IEnumerable<Exhibit> GetAll() => _repository.GetAll();

        public IEnumerable<IDisplayable> SortBy<TKey>(Func<IDisplayable, TKey> keySelector, bool descending = false)
            => descending
                ? _repository.GetAll().OrderByDescending(e => keySelector(e))
                : _repository.GetAll().OrderBy(e => keySelector(e));

        public IEnumerable<IDisplayable> Filter(Func<IDisplayable, bool> predicate)
            => _repository.GetAll().Where(e => predicate(e));

        public IEnumerable<IDisplayable> FilterByMinCondition(int minCondition)
            => Filter(e => e.Condition >= minCondition);

        public DisplayCheck PlaceInHall(int exhibitId, Hall hall)
        {
            Exhibit? exhibit = _repository.GetById(exhibitId);
            if (exhibit is null)
                return new DisplayCheck(false, $"експонат з Id={exhibitId} не знайдено");

            DisplayCheck check = exhibit.CanBeDisplayedIn(hall);
            if (check.CanDisplay)
                exhibit.PlaceIn(hall, _repository.Update);
            return check;
        }

        public IEnumerable<(IDisplayable Exhibit, DisplayCheck Check)> GetPlacementReport(Hall hall)
            => _repository.GetAll().Select(e => ((IDisplayable)e, e.CanBeDisplayedIn(hall)));

        public decimal GetTotalInsuranceValue(string hallName)
            => _repository.GetAll()
                .Where(e => e.IsOnDisplay && e.CurrentHall == hallName)
                .Sum(e => e.CalculateInsuranceValue());
    }
}
