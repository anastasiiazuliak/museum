using System.Text.Json;
using Museum.Data.Interfaces;

namespace Museum.Data.Repositories
{
    internal static class FileStorage<T, TId>
        where T : class, IEntity<TId>
        where TId : notnull
    {
        public static List<T> Load(string path, Func<Stream, List<T>?> deserialize)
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

        public static async Task SaveAsync(string path, List<T> items,
            Func<Stream, List<T>, CancellationToken, Task> serialize, CancellationToken cancellationToken)
        {
            string directory = Path.GetDirectoryName(path)!;
            string tempPath = Path.Combine(directory, $"{Guid.NewGuid():N}.tmp");

            try
            {
                Directory.CreateDirectory(directory);
                await using (FileStream stream = new(tempPath, FileMode.CreateNew, FileAccess.Write,
                    FileShare.None, bufferSize: 4096, useAsync: true))
                {
                    await serialize(stream, items, cancellationToken).ConfigureAwait(false);
                }

                cancellationToken.ThrowIfCancellationRequested();
                File.Move(tempPath, path, overwrite: true);
            }
            catch (OperationCanceledException)
            {
                TryDeleteTempFile(tempPath);
                throw;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException
                or JsonException or InvalidOperationException)
            {
                TryDeleteTempFile(tempPath);
                throw new IOException($"Не вдалося зберегти дані у «{path}». {ex.Message}", ex);
            }
        }

        private static void TryDeleteTempFile(string tempPath)
        {
            try
            {
                File.Delete(tempPath);
            }
            catch (Exception cleanupError) when (cleanupError is IOException or UnauthorizedAccessException)
            {
                Console.Error.WriteLine($"Не вдалося видалити тимчасовий файл «{tempPath}». {cleanupError.Message}");
            }
        }
    }
}
