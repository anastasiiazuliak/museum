using System;
using System.Collections.Generic;
using System.Text;

namespace Museum.Data.Models
{
    public class Hall
    {
        public string Name { get; init; } = "";
        public int LightLux { get; init; }
        public int Humidity { get; init; }  // вологість
        public double MaxWeightKg { get; init; }
        public bool HasGlassCase { get; init; }
    }

    public record DisplayCheck(bool CanDisplay, string Reason);
}
