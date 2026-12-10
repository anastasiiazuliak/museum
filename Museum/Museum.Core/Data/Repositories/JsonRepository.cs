using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;
using Museum.Data.Interfaces;

namespace Museum.Data.Repositories
{
    public sealed class JsonRepository<T, TId> : IRepository<T, TId>
        where T : class, IEntity<TId>
        where TId : notnull
    {
        private static readonly JsonSerializerOptions Options = new()
        {
            WriteIndented = true,
            Encoder = JavaScriptEncoder.Create(UnicodeRanges.BasicLatin, UnicodeRanges.Cyrillic)
        };

        private readonly InMemoryRepository<T, TId> _repository;

        public JsonRepository(string path)
        {
            string fullPath = Path.GetFullPath(path);
            _repository = new InMemoryRepository<T, TId>(
                FileStorage<T, TId>.Load(fullPath, stream => JsonSerializer.Deserialize<List<T>>(stream, Options)),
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

        private static Task SerializeAsync(Stream stream, List<T> items, CancellationToken cancellationToken)
            => JsonSerializer.SerializeAsync(stream, items, Options, cancellationToken);
    }
}
