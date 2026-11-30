using System;
using System.Collections.Generic;
using System.Text;

namespace Museum.Data.Models
{
    public class Painting : Exhibit
    {
        public string Author { get; set; } = "";
        public string Style { get; set; } = "";
        public string Technique { get; set; } = "";
        public double Width { get; set; }
        public double Height { get; set; }
        public int MaxLightLux { get; set; } = 150;

        public Painting() { }

        public Painting(string name, string author, string style, int year, string technique, double width, double height)
            : base(name)
        {
            Author = author;
            Style = style;
            Year = year;
            Technique = technique;
            Width = width;
            Height = height;
        }

        public override decimal CalculateInsuranceValue()
            => (decimal)(Width * Height) * 500 * AgeFactor * ConditionFactor;

        public override DisplayCheck CanBeDisplayedIn(Hall hall)
        {
            if (hall.LightLux > MaxLightLux)
                return new(false, $"освітленість {hall.LightLux}  перевищує допустимі {MaxLightLux} значння");
            if (hall.Humidity < 40 || hall.Humidity > 60)
                return new(false, $"вологість {hall.Humidity}% поза допустимими межами 40–60%");

            return new(true, "умови відповідають");
        }
    }
}
