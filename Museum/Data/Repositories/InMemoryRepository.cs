using System;
using System.Collections.Generic;
using System.Linq;
using Museum.Data.Interfaces;

namespace Museum.Data.Repositories
{
    internal class InMemoryRepository<T, TId> : IRepository<T, TId>
        where T : class, IEntity<TId>
        where TId : notnull
    {
        private List<T> _items;

        public InMemoryRepository() : this(new List<T>()) { }

        protected InMemoryRepository(List<T> items)
        {
            _items = items;
        }

        public void Add(T item)
        {
            ArgumentNullException.ThrowIfNull(item);
            if (GetById(item.Id) is not null)
                throw new InvalidOperationException($"Запис з Id = {item.Id} уже існує.");

            Commit(new List<T>(_items) { item });
        }

        public T? GetById(TId id) => _items.Find(item => EqualityComparer<TId>.Default.Equals(item.Id, id));

        public IEnumerable<T> GetAll() => _items.ToList();

        public void Update(T item)
        {
            ArgumentNullException.ThrowIfNull(item);
            int index = FindIndex(item.Id);
            if (index < 0)
                throw new KeyNotFoundException($"Запис з Id = {item.Id} не знайдено.");

            Commit(new List<T>(_items) { [index] = item });
        }

        public bool Remove(TId id)
        {
            int index = FindIndex(id);
            if (index < 0)
                return false;

            List<T> items = new(_items);
            items.RemoveAt(index);
            Commit(items);
            return true;
        }

        private int FindIndex(TId id) => _items.FindIndex(item => EqualityComparer<TId>.Default.Equals(item.Id, id));

        private void Commit(List<T> items)
        {
            SaveData(items);
            _items = items;
        }

        protected virtual void SaveData(List<T> items) { }
    }
}
