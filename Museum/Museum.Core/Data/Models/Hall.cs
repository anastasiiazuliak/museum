using System;
using System.Collections.Generic;
using System.Text;
using Museum.Data.Interfaces;

namespace Museum.Data.Models
{
    public class Hall : IEntity<Guid>
    {
        public Guid Id { get; init; }
        public string Name { get; init; } = "";
        public int LightLux { get; init; }
        public int Humidity { get; init; }
        public double MaxWeightKg { get; init; }
        public bool HasGlassCase { get; init; }
    }

    public record DisplayCheck(bool CanDisplay, string Reason);
}
