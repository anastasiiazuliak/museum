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
        private Guid _currentHallId;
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
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        public Guid CurrentHallId { get => _currentHallId; init => _currentHallId = value; }
        public string? RemovalReason { get => _removalReason; init => _removalReason = value; }

        public bool ShouldSerializeCurrentHallId() => CurrentHallId != Guid.Empty;

        protected Exhibit() { }

        protected Exhibit(string name)
        {
            _id = NextId();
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
            _currentHallId = hall.Id;
            _removalReason = null;
        }

        internal static int NextId() => checked((int)Interlocked.Increment(ref _lastId));

        internal Exhibit Copy() => (Exhibit)MemberwiseClone();

        internal void Initialize(int id, string name, int year, int condition, Exhibit? existing)
        {
            _id = id;
            Name = name;
            Year = year;
            Condition = condition;
            if (existing is not null)
                (_isOnDisplay, _currentHall, _currentHallId, _removalReason) =
                    (existing.IsOnDisplay, existing.CurrentHall, existing.CurrentHallId, existing.RemovalReason);
        }

        public void RemoveFromDisplay(string reason)
        {
            if (!IsOnDisplay) return;
            _isOnDisplay = false;
            _currentHall = null;
            _currentHallId = Guid.Empty;
            _removalReason = reason;
        }
        protected decimal ConditionFactor => Condition / 10m;
        protected decimal AgeFactor => 1 + (DateTime.Now.Year - Year) / 100m;
    }
}
