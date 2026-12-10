using System.Globalization;

namespace Museum.Data.Models;

public sealed class HallDraft
{
    public string Name { get; set; } = "";
    public string LightLux { get; set; } = "";
    public string Humidity { get; set; } = "";
    public string MaxWeightKg { get; set; } = "";
    public bool HasGlassCase { get; set; }

    public static HallDraft FromHall(Hall hall) => new()
    {
        Name = hall.Name,
        LightLux = hall.LightLux.ToString(CultureInfo.CurrentCulture),
        Humidity = hall.Humidity.ToString(CultureInfo.CurrentCulture),
        MaxWeightKg = hall.MaxWeightKg.ToString(CultureInfo.CurrentCulture),
        HasGlassCase = hall.HasGlassCase
    };
}
