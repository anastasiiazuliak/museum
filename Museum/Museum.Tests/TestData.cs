using System.Text.Json;
using Museum.Data.Models;

namespace Museum.Tests;

internal static class TestData
{
    public static T Read<T>(string fileName)
        => JsonSerializer.Deserialize<T>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", fileName)))
            ?? throw new InvalidDataException(fileName);

    public static Hall[] LegacyHalls() => Read<Hall[]>("legacy-halls.json");
}
