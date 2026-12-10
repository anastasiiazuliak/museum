using System.Globalization;
using Museum.Data.Exceptions;
using Museum.Data.Models;

namespace Museum.Data.Managers;

internal static class ExhibitFactory
{
    public static Exhibit Create(ExhibitDraft draft, ExhibitKind kind, Exhibit? existing)
    {
        string name = Required(draft.Name, "Назва");
        int year = Integer(draft.Year, "Рік", -10_000, DateTime.Today.Year);
        if (year == 0)
            throw new ExhibitValidationException("Укажіть від’ємний рік для дати до нашої ери. Нульовий рік не використовується.");

        int condition = Integer(draft.Condition, "Стан", 1, 10);
        Exhibit exhibit = kind switch
        {
            ExhibitKind.Painting => new Painting
            {
                Author = Required(draft.Author, "Автор"),
                Style = Required(draft.Style, "Стиль"),
                Technique = Required(draft.Technique, "Техніка"),
                Width = PositiveNumber(draft.Width, "Ширина"),
                Height = PositiveNumber(draft.Height, "Висота"),
                MaxLightLux = Integer(draft.MaxLightLux, "Граничне освітлення", 1, 100_000)
            },
            ExhibitKind.Sculpture => new Sculpture
            {
                Author = Required(draft.Author, "Автор"),
                Style = Required(draft.Style, "Стиль"),
                Material = Required(draft.Material, "Матеріал"),
                Height = PositiveNumber(draft.Height, "Висота"),
                Weight = PositiveNumber(draft.Weight, "Вага")
            },
            ExhibitKind.Artifact => new Artifact
            {
                Era = Required(draft.Era, "Епоха"),
                Civilization = Required(draft.Civilization, "Культура"),
                Material = Required(draft.Material, "Матеріал"),
                DiscoveryLocation = Required(draft.DiscoveryLocation, "Місце знахідки"),
                ExcavationDate = ReadExcavationDate(draft.ExcavationDate, year)
            },
            _ => throw new ExhibitValidationException("Оберіть тип експоната.")
        };

        exhibit.Initialize(existing?.Id ?? Exhibit.NextId(), name, year, condition, existing);
        return exhibit;
    }

    private static string Required(string input, string label)
    {
        if (string.IsNullOrWhiteSpace(input) || input.Trim().Length > 120)
            throw new ExhibitValidationException($"«{label}» має містити від 1 до 120 символів.");

        return input.Trim();
    }

    private static int Integer(string input, string label, int min, int max)
    {
        if (!int.TryParse(input, out int value) || value < min || value > max)
            throw new ExhibitValidationException($"«{label}» має бути цілим числом від {min} до {max}.");

        return value;
    }

    private static double PositiveNumber(string input, string label)
    {
        if (!double.TryParse(input.Replace(',', '.'), NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingWhite
                | NumberStyles.AllowTrailingWhite, CultureInfo.InvariantCulture, out double value) ||
            !double.IsFinite(value) || value <= 0 || value > 1_000_000)
        {
            throw new ExhibitValidationException($"«{label}» має бути числом більше 0 і не більше 1 000 000.");
        }

        return value;
    }

    private static DateTime ReadExcavationDate(string input, int year)
    {
        if (!DateTime.TryParseExact(input.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out DateTime date))
        {
            throw new ExhibitValidationException("Укажіть дату знахідки у форматі РРРР-ММ-ДД.");
        }

        if (date > DateTime.Today || date.Year < year)
            throw new ExhibitValidationException("Дата знахідки має бути між роком створення експоната й сьогодні.");

        return date;
    }
}
