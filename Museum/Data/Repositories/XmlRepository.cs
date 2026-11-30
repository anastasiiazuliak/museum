using System.Xml.Serialization;
using Museum.Data.Interfaces;

namespace Museum.Data.Repositories
{
    internal sealed class XmlRepository<T, TId> : FileRepository<T, TId>
        where T : class, IEntity<TId>
        where TId : notnull
    {
        private static readonly XmlSerializer Serializer = new(typeof(List<T>));

        public XmlRepository(string path) : base(path, stream => (List<T>?)Serializer.Deserialize(stream)) { }

        protected override void Serialize(Stream stream, List<T> items)
            => Serializer.Serialize(stream, items);
    }
}
