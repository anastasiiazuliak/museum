using System.Globalization;

namespace Museum.Data.Models;

public enum ExhibitKind
{
    Painting,
    Sculpture,
    Artifact
}

public sealed class ExhibitDraft
{
    public string Name { get; set; } = "";
    public string Year { get; set; } = "";
    public string Condition { get; set; } = "10";
    public string Author { get; set; } = "";
    public string Style { get; set; } = "";
    public string Technique { get; set; } = "";
    public string Width { get; set; } = "";
    public string Height { get; set; } = "";
    public string MaxLightLux { get; set; } = "150";
    public string Material { get; set; } = "";
    public string Weight { get; set; } = "";
    public string Era { get; set; } = "";
    public string Civilization { get; set; } = "";
    public string DiscoveryLocation { get; set; } = "";
    public string ExcavationDate { get; set; } = "";

    public static ExhibitDraft FromExhibit(Exhibit exhibit)
    {
        ExhibitDraft draft = new()
        {
            Name = exhibit.Name,
            Year = exhibit.Year.ToString(CultureInfo.CurrentCulture),
            Condition = exhibit.Condition.ToString(CultureInfo.CurrentCulture)
        };

        switch (exhibit)
        {
            case Painting painting:
                draft.Author = painting.Author;
                draft.Style = painting.Style;
                draft.Technique = painting.Technique;
                draft.Width = painting.Width.ToString(CultureInfo.CurrentCulture);
                draft.Height = painting.Height.ToString(CultureInfo.CurrentCulture);
                draft.MaxLightLux = painting.MaxLightLux.ToString(CultureInfo.CurrentCulture);
                break;
            case Sculpture sculpture:
                draft.Author = sculpture.Author;
                draft.Style = sculpture.Style;
                draft.Material = sculpture.Material;
                draft.Height = sculpture.Height.ToString(CultureInfo.CurrentCulture);
                draft.Weight = sculpture.Weight.ToString(CultureInfo.CurrentCulture);
                break;
            case Artifact artifact:
                draft.Era = artifact.Era;
                draft.Civilization = artifact.Civilization;
                draft.Material = artifact.Material;
                draft.DiscoveryLocation = artifact.DiscoveryLocation;
                draft.ExcavationDate = artifact.ExcavationDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                break;
        }

        return draft;
    }
}
