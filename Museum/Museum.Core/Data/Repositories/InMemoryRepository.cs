using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Museum.Data.Interfaces;

namespace Museum.Data.Repositories
{
    public sealed class InMemoryRepository<T, TId> : IRepository<T, TId>
        where T : class, IEntity<TId>
        where TId : notnull
    {
        private volatile List<T> _items;
        private readonly Func<List<T>, CancellationToken, Task> _saveAsync;

        private readonly SemaphoreSlim _writeLock = new(1, 1);

        public InMemoryRepository() : this(new List<T>(), static (_, _) => Task.CompletedTask) { }

        internal InMemoryRepository(List<T> items, Func<List<T>, CancellationToken, Task> saveAsync)
        {
            _items = items;
            _saveAsync = saveAsync;
        }

        public async Task AddAsync(T item, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(item);
            await _writeLock.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                if (FindIndex(item.Id) >= 0)
                    throw new InvalidOperationException($"Запис з Id = {item.Id} уже існує.");

                await CommitAsync(new List<T>(_items) { item }, cancellationToken).ConfigureAwait(false);
            }
            finally
            {
                _writeLock.Release();
            }
        }

        public Task<T?> GetByIdAsync(TId id, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(_items.Find(item => EqualityComparer<TId>.Default.Equals(item.Id, id)));
        }

        public Task<IEnumerable<T>> GetAllAsync(CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult<IEnumerable<T>>(_items.ToList());
        }

        public async Task UpdateAsync(T item, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(item);
            await _writeLock.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                int index = FindIndex(item.Id);
                if (index < 0)
                    throw new KeyNotFoundException($"Запис з Id = {item.Id} не знайдено.");

                await CommitAsync(new List<T>(_items) { [index] = item }, cancellationToken).ConfigureAwait(false);
            }
            finally
            {
                _writeLock.Release();
            }
        }

        public async Task<bool> RemoveAsync(TId id, CancellationToken cancellationToken = default)
        {
            await _writeLock.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                int index = FindIndex(id);
                if (index < 0)
                    return false;

                List<T> items = new(_items);
                items.RemoveAt(index);
                await CommitAsync(items, cancellationToken).ConfigureAwait(false);
                return true;
            }
            finally
            {
                _writeLock.Release();
            }
        }

        private int FindIndex(TId id) => _items.FindIndex(item => EqualityComparer<TId>.Default.Equals(item.Id, id));

        private async Task CommitAsync(List<T> items, CancellationToken cancellationToken)
        {
            await _saveAsync(items, cancellationToken).ConfigureAwait(false);
            _items = items;
        }
    }
}
