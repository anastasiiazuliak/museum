using Museum.Data.Models;

namespace Museum.ViewModels;

internal sealed record ExhibitKindOption(ExhibitKind? Kind, string Label);

internal sealed class ExhibitRow(Exhibit exhibit, Func<Exhibit, Hall?> resolveHall)
{
    public Exhibit Exhibit { get; } = exhibit;
    public int Id => Exhibit.Id;
    public string Name => Exhibit.Name;
    public int Year => Exhibit.Year;
    public string Condition => $"{Exhibit.Condition}/10";
    public string Location => resolveHall(Exhibit)?.Name ?? Exhibit.CurrentHall ?? "У фондах";
    public string TypeLabel => Kind switch
    {
        ExhibitKind.Painting => "Картина",
        ExhibitKind.Sculpture => "Скульптура",
        ExhibitKind.Artifact => "Артефакт",
        _ => throw new InvalidOperationException("Невідомий тип експоната.")
    };

    public ExhibitKind Kind => Exhibit switch
    {
        Painting => ExhibitKind.Painting,
        Sculpture => ExhibitKind.Sculpture,
        Artifact => ExhibitKind.Artifact,
        _ => throw new InvalidOperationException("Невідомий тип експоната.")
    };
}
