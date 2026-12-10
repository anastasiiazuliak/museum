using Museum.Data.Configuration;
using Museum.Data.Interfaces;
using Museum.Data.Models;
using Museum.Data.Repositories;

namespace Museum.Infrastructure;

internal sealed record MuseumStorage(IRepository<Exhibit, int> Repository, IRepository<Hall, Guid> Halls, string Format)
{
    public static MuseumStorage Open(string configPath)
    {
        StorageConfig config = ConfigReader.Read(configPath).Storage;
        if (config.Type.Equals("InMemory", StringComparison.OrdinalIgnoreCase))
            return new(new InMemoryRepository<Exhibit, int>(), new InMemoryRepository<Hall, Guid>(), "InMemory");

        if (config.Type.Equals("Json", StringComparison.OrdinalIgnoreCase))
        {
            string path = config.GetFilePath(configPath, "exhibits.json");
            return new(new JsonRepository<Exhibit, int>(path),
                new JsonRepository<Hall, Guid>(Path.ChangeExtension(path, "halls.json")), "JSON");
        }

        if (config.Type.Equals("Xml", StringComparison.OrdinalIgnoreCase))
        {
            string path = config.GetFilePath(configPath, "exhibits.xml");
            return new(new XmlRepository<Exhibit, int>(path),
                new XmlRepository<Hall, Guid>(Path.ChangeExtension(path, "halls.xml")), "XML");
        }

        throw new IOException($"Невідомий тип сховища «{config.Type}». Доступні Json, Xml та InMemory.");
    }
}
