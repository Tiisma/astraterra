using Vintagestory.API.Common;

namespace AstraTerra.Observation;

/// <summary>
/// What sets one sextant apart from another, read from the item's <c>sextant</c> attribute.
/// Anything an item leaves out is what the brass sextant has. How finely it reads is
/// <see cref="InstrumentResolution"/>'s business, as for every other instrument.
/// </summary>
/// <param name="Field">What the eyepiece shows, as a share of the naked-eye field.</param>
/// <param name="DrumStepDeg">What one notch of the wheel moves the arm.</param>
/// <param name="ContactDeg">How close a body has to be brought to the horizon before the two are touching.</param>
/// <param name="Shades">The glasses it carries, in the order they swing in.</param>
public sealed record SextantOptics(
    float Field,
    double DrumStepDeg,
    double ContactDeg,
    IReadOnlyList<SextantShade> Shades)
{
    public static readonly SextantOptics Brass = new(
        0.35f,
        5.0 / 60.0,
        0.25,
        [SextantShade.Red, SextantShade.Green, SextantShade.Smoke]);

    private const string Attribute = "sextant";

    public static SextantOptics OfInstrument(CollectibleObject? item)
    {
        var declared = item?.Attributes?[Attribute];
        if (declared is null || !declared.Exists)
        {
            return Brass;
        }

        var shades = declared["shades"].Exists
            ? declared["shades"].AsArray<string>([])
                .Select(name => Enum.TryParse<SextantShade>(name, ignoreCase: true, out var shade) ? shade : SextantShade.Clear)
                .Where(shade => shade != SextantShade.Clear)
                .Distinct()
                .ToArray()
            : Brass.Shades;
        return new SextantOptics(
            Math.Clamp(declared["field"].AsFloat(Brass.Field), 0.05f, 1f),
            Math.Clamp(declared["drumStepArcmin"].AsDouble(Brass.DrumStepDeg * 60.0), 0.5, 600.0) / 60.0,
            Math.Clamp(declared["contactArcmin"].AsDouble(Brass.ContactDeg * 60.0), 1.0, 300.0) / 60.0,
            shades);
    }

    /// <summary>The glass after this one, coming back round to none.</summary>
    public SextantShade NextShade(SextantShade shade)
    {
        for (var i = 0; i < Shades.Count - 1; i++)
        {
            if (Shades[i] == shade)
            {
                return Shades[i + 1];
            }
        }

        return shade == SextantShade.Clear && Shades.Count > 0 ? Shades[0] : SextantShade.Clear;
    }
}
