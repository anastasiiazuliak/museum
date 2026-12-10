using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

namespace Museum.Data.Interfaces
{
    public interface IRepository<T, TId> where T : IEntity<TId>
    {
        Task AddAsync(T entity, CancellationToken cancellationToken = default);
        Task<T?> GetByIdAsync(TId id, CancellationToken cancellationToken = default);
        Task<IEnumerable<T>> GetAllAsync(CancellationToken cancellationToken = default);
        Task UpdateAsync(T entity, CancellationToken cancellationToken = default);
        Task<bool> RemoveAsync(TId id, CancellationToken cancellationToken = default);
    }
}
