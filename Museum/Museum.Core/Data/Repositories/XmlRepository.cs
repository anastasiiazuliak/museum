using System.Xml.Serialization;
using Museum.Data.Interfaces;

namespace Museum.Data.Repositories
{
    public sealed class XmlRepository<T, TId> : IRepository<T, TId>
        where T : class, IEntity<TId>
        where TId : notnull
    {
        private static readonly XmlSerializer Serializer = new(typeof(List<T>));

        private readonly InMemoryRepository<T, TId> _repository;

        public XmlRepository(string path)
        {
            string fullPath = Path.GetFullPath(path);
            _repository = new InMemoryRepository<T, TId>(
                FileStorage<T, TId>.Load(fullPath, stream => (List<T>?)Serializer.Deserialize(stream)),
                (items, cancellationToken) => FileStorage<T, TId>.SaveAsync(fullPath, items, SerializeAsync, cancellationToken));
        }

        public Task AddAsync(T item, CancellationToken cancellationToken = default)
            => _repository.AddAsync(item, cancellationToken);

        public Task<T?> GetByIdAsync(TId id, CancellationToken cancellationToken = default)
            => _repository.GetByIdAsync(id, cancellationToken);

        public Task<IEnumerable<T>> GetAllAsync(CancellationToken cancellationToken = default)
            => _repository.GetAllAsync(cancellationToken);

        public Task UpdateAsync(T item, CancellationToken cancellationToken = default)
            => _repository.UpdateAsync(item, cancellationToken);

        public Task<bool> RemoveAsync(TId id, CancellationToken cancellationToken = default)
            => _repository.RemoveAsync(id, cancellationToken);

        private static async Task SerializeAsync(Stream stream, List<T> items, CancellationToken cancellationToken)
        {
            using MemoryStream buffer = new();
            Serializer.Serialize(buffer, items);
            buffer.Position = 0;
            await buffer.CopyToAsync(stream, cancellationToken).ConfigureAwait(false);
            await stream.FlushAsync(cancellationToken).ConfigureAwait(false);
        }
    }
}
