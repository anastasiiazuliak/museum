using System;
using System.Collections.Generic;
using System.Text;
using Museum.Data.Models;

namespace Museum.Data.Interfaces
{
    internal interface IDisplayable
    {
        bool IsOnDisplay { get; }
        string? CurrentHall { get; }

        public string Name { get; set; }
        public int Year { get; set; }
        int Condition { get; }

        decimal CalculateInsuranceValue();
        DisplayCheck CanBeDisplayedIn(Hall hall);
        void PlaceIn(Hall hall);
        void RemoveFromDisplay(string reason);
    }
}