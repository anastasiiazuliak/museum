using Museum.Data.Models;

namespace Museum.Tests;

public sealed class DisplayRulesTests
{
    private static readonly DisplayCases Cases = TestData.Read<DisplayCases>("display-cases.json");

    public static IEnumerable<object[]> PaintingCases => Cases.Paintings.Select(item => new object[] { item.Light, item.Humidity, item.Expected });
    public static IEnumerable<object[]> SculptureCases => Cases.Sculptures.Select(item => new object[] { item.Weight, item.Expected });
    public static IEnumerable<object[]> ArtifactCases => Cases.Artifacts.Select(item => new object[] { item.Humidity, item.GlassCase, item.Expected });

    [Theory]
    [MemberData(nameof(PaintingCases))]
    public void PaintingChecksLightAndHumidity(int light, int humidity, bool expected)
    {
        // Arrange
        Exhibit painting = new Painting { MaxLightLux = 120 };
        var hall = new Hall { LightLux = light, Humidity = humidity };

        // Act
        DisplayCheck check = painting.CanBeDisplayedIn(hall);

        // Assert
        Assert.Equal(expected, check.CanDisplay);
    }

    [Theory]
    [MemberData(nameof(SculptureCases))]
    public void SculptureChecksWeightLimit(double weight, bool expected)
    {
        // Arrange
        Exhibit sculpture = new Sculpture { Weight = weight };
        var hall = new Hall { MaxWeightKg = 600 };

        // Act
        DisplayCheck check = sculpture.CanBeDisplayedIn(hall);

        // Assert
        Assert.Equal(expected, check.CanDisplay);
    }

    [Theory]
    [MemberData(nameof(ArtifactCases))]
    public void ArtifactNeedsGlassCaseAndControlledHumidity(int humidity, bool glassCase, bool expected)
    {
        // Arrange
        Exhibit artifact = new Artifact();
        var hall = new Hall { Humidity = humidity, HasGlassCase = glassCase };

        // Act
        DisplayCheck check = artifact.CanBeDisplayedIn(hall);

        // Assert
        Assert.Equal(expected, check.CanDisplay);
    }

    private sealed record DisplayCases(PaintingCase[] Paintings, SculptureCase[] Sculptures, ArtifactCase[] Artifacts);
    private sealed record PaintingCase(int Light, int Humidity, bool Expected);
    private sealed record SculptureCase(double Weight, bool Expected);
    private sealed record ArtifactCase(int Humidity, bool GlassCase, bool Expected);
}
