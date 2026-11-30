using System;
using System.Collections.Generic;
using System.Text;

namespace Museum.Data.Models
{
    public class Artifact : Exhibit
    {
        public string Era { get; set; } = "";
        public DateTime ExcavationDate { get; set; }
        public string Civilization { get; set; } = "";
        public string Material { get; set; } = "";
        public string DiscoveryLocation { get; set; } = "";

        public Artifact() { }

        public Artifact(string name, string era, int year, DateTime excavationDate, string civilization, string material, string discoveryLocation)
            : base(name)
        {
            Era = era;
            Year = year;
            ExcavationDate = excavationDate;
            Civilization = civilization;
            Material = material;
            DiscoveryLocation = discoveryLocation;
        }

        public override decimal CalculateInsuranceValue()
            => 20_000m * AgeFactor * ConditionFactor;

        public override DisplayCheck CanBeDisplayedIn(Hall hall)
        {
            if (!hall.HasGlassCase)
                return new(false, "потребує закритої вітрини");
            if (hall.Humidity > 55)
                return new(false, $"вологість {hall.Humidity}% перевищує допустимі 55%");

            return new(true, "умови відповідають");
        }
    }
}
