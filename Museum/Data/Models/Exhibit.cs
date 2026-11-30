using System;
using System.Text.Json.Serialization;
using System.Threading;
using System.Xml.Serialization;
using Museum.Data.Interfaces;

namespace Museum.Data.Models
{
    [JsonDerivedType(typeof(Painting), "painting")]
    [JsonDerivedType(typeof(Sculpture), "sculpture")]
    [JsonDerivedType(typeof(Artifact), "artifact")]

    [XmlInclude(typeof(Painting))]
    [XmlInclude(typeof(Sculpture))]
    [XmlInclude(typeof(Artifact))]
    public abstract class Exhibit : IDisplayable, IEntity<int>
    {
        private static long _lastId;
        private int _id;
        private bool _isOnDisplay;
        private string? _currentHall;
        private string? _removalReason;

        public int Id
        {
            get => _id;
            init
            {
                _id = value;
                long lastId = Interlocked.Read(ref _lastId);
                while (lastId < value)
                {
                    long previous = Interlocked.CompareExchange(ref _lastId, value, lastId);
                    if (previous == lastId)
                        break;
                    lastId = previous;
                }
            }
        }

        public string Name { get; set; } = "";

        public int Year { get; set; }

        private int _condition = 10;
        public int Condition
        {
            get => _condition;
            set => _condition = Math.Clamp(value, 1, 10);
        }

        public bool IsOnDisplay { get => _isOnDisplay; init => _isOnDisplay = value; }
        public string? CurrentHall { get => _currentHall; init => _currentHall = value; }
        public string? RemovalReason { get => _removalReason; init => _removalReason = value; }

        protected Exhibit() { }

        protected Exhibit(string name)
        {
            _id = checked((int)Interlocked.Increment(ref _lastId));
            Name = name;
        }

        public abstract decimal CalculateInsuranceValue();

        public abstract DisplayCheck CanBeDisplayedIn(Hall hall);

        public void PlaceIn(Hall hall)
        {
            DisplayCheck check = CanBeDisplayedIn(hall);
            if (!check.CanDisplay)
                throw new InvalidOperationException($"Не можна розмістити «{Name}»: {check.Reason}");

            _isOnDisplay = true;
            _currentHall = hall.Name;
            _removalReason = null;
        }

        internal void PlaceIn(Hall hall, Action<Exhibit> save)
        {
            var previous = (_isOnDisplay, _currentHall, _removalReason);
            PlaceIn(hall);
            try
            {
                save(this);
            }
            catch
            {
                (_isOnDisplay, _currentHall, _removalReason) = previous;
                throw;
            }
        }

        public void RemoveFromDisplay(string reason)
        {
            if (!IsOnDisplay) return;
            _isOnDisplay = false;
            _currentHall = null;
            _removalReason = reason;
        }
        protected decimal ConditionFactor => Condition / 10m;
        protected decimal AgeFactor => 1 + (DateTime.Now.Year - Year) / 100m;
    }
}
