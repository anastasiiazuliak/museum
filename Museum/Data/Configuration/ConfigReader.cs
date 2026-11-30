using System.Text.Json;

namespace Museum.Data.Configuration
{
    internal static class ConfigReader
    {
        public static AppConfig Read(string path)
        {
            try
            {
                using FileStream stream = File.OpenRead(path);
                AppConfig? config = JsonSerializer.Deserialize<AppConfig>(stream);
                if (string.IsNullOrWhiteSpace(config?.Storage?.Type))
                    throw new JsonException("Вкажіть параметр Storage.Type.");

                return config;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
            {
                throw new IOException($"Не вдалося прочитати конфігурацію «{path}». {ex.Message}", ex);
            }
        }
    }

    internal sealed record AppConfig(StorageConfig Storage);

    internal sealed record StorageConfig(string Type, string? Path)
    {
        public string GetFilePath(string configPath, string fileName)
        {
            if (string.IsNullOrWhiteSpace(Path))
                throw new IOException("Вкажіть параметр Storage.Path для файлового сховища.");

            try
            {
                string directory = System.IO.Path.GetDirectoryName(configPath)!;
                string fullPath = System.IO.Path.GetFullPath(Path, directory);
                return System.IO.Path.EndsInDirectorySeparator(fullPath) || Directory.Exists(fullPath)
                    ? System.IO.Path.Combine(fullPath, fileName)
                    : fullPath;
            }
            catch (ArgumentException ex)
            {
                throw new IOException($"Некоректний шлях до сховища «{Path}». {ex.Message}", ex);
            }
        }
    }
}
