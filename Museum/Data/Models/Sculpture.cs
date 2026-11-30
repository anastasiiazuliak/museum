using System;
using System.Collections.Generic;
using System.Text;

namespace Museum.Data.Models
{
    public class Sculpture : Exhibit
    {
        public string Author { get; set; } = "";
        public string Style { get; set; } = "";
        public string Material { get; set; } = "";
        public double Height { get; set; }
        public double Weight { get; set; }

        public Sculpture() { }

        public Sculpture(string name, string author, string style, int year, string material, double height, double weight)
            : base(name)
        {
            Author = author;
            Style = style;
            Year = year;
            Material = material;
            Height = height;
            Weight = weight;
        }

        public override decimal CalculateInsuranceValue()
            => (decimal)Weight * 300 * AgeFactor * ConditionFactor;

        public override DisplayCheck CanBeDisplayedIn(Hall hall)
        {
            if (Weight > hall.MaxWeightKg)
                return new(false, $"вага {Weight} кг перевищує допустимі {hall.MaxWeightKg} кг для цього залу");

            return new(true, "умови відповідають");
        }
    }
}
