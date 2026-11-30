using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

namespace Museum.Data.Interfaces
{
    internal interface IRepository<T, TId> where T : IEntity<TId>
    {
        void Add(T entity);
        T? GetById(TId id);
        IEnumerable<T> GetAll();
        void Update(T entity);
        bool Remove(TId id);
    }
}
