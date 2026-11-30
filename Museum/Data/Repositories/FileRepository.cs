using System.Text.Json;
using Museum.Data.Interfaces;

namespace Museum.Data.Repositories
{
    internal abstract class FileRepository<T, TId> : InMemoryRepository<T, TId>
        where T : class, IEntity<TId>
        where TId : notnull
    {
        private readonly string _path;

        protected FileRepository(string path, Func<Stream, List<T>?> deserialize)
            : base(LoadData(path, deserialize))
        {
            _path = Path.GetFullPath(path);
        }

        private static List<T> LoadData(string path, Func<Stream, List<T>?> deserialize)
        {
            try
            {
                using FileStream stream = File.OpenRead(path);
                List<T>? items = deserialize(stream);
                HashSet<TId> ids = new();
                if (items is null || items.Any(item => item is null ||
                    EqualityComparer<TId>.Default.Equals(item.Id, default) || !ids.Add(item.Id)))
                {
                    throw new InvalidDataException("Некоректна колекція записів або повторювані чи відсутні ID.");
                }

                return items;
            }
            catch (FileNotFoundException)
            {
                return new List<T>();
            }
            catch (DirectoryNotFoundException)
            {
                return new List<T>();
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException
                or JsonException or InvalidOperationException or InvalidDataException)
            {
                throw new IOException($"Не вдалося прочитати сховище «{path}». {ex.Message}", ex);
            }
        }

        protected sealed override void SaveData(List<T> items)
        {
            string directory = Path.GetDirectoryName(_path)!;
            string tempPath = Path.Combine(directory, $"{Guid.NewGuid():N}.tmp");

            try
            {
                Directory.CreateDirectory(directory);
                using (FileStream stream = new(tempPath, FileMode.CreateNew, FileAccess.Write))
                {
                    Serialize(stream, items);
                }

                File.Move(tempPath, _path, overwrite: true);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException
                or JsonException or InvalidOperationException)
            {
                try
                {
                    File.Delete(tempPath);
                }
                catch (Exception cleanupError) when (cleanupError is IOException or UnauthorizedAccessException)
                {
                    Console.Error.WriteLine($"Не вдалося видалити тимчасовий файл «{tempPath}». {cleanupError.Message}");
                }

                throw new IOException($"Не вдалося зберегти дані у «{_path}». {ex.Message}", ex);
            }
        }

        protected abstract void Serialize(Stream stream, List<T> items);
    }
}
