using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;
using Museum.Data.Interfaces;

namespace Museum.Data.Repositories
{
    internal sealed class JsonRepository<T, TId> : FileRepository<T, TId>
        where T : class, IEntity<TId>
        where TId : notnull
    {
        private static readonly JsonSerializerOptions Options = new()
        {
            WriteIndented = true,
            Encoder = JavaScriptEncoder.Create(UnicodeRanges.BasicLatin, UnicodeRanges.Cyrillic)
        };

        public JsonRepository(string path) : base(path, stream => JsonSerializer.Deserialize<List<T>>(stream, Options)) { }

        protected override void Serialize(Stream stream, List<T> items)
            => JsonSerializer.Serialize(stream, items, Options);
    }
}
