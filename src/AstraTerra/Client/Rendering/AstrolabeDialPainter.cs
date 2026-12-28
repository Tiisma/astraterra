using AstraTerra.Astronomy;
using Cairo;

namespace AstraTerra.Client.Rendering;

/// <summary>What the star map carries at one moment.</summary>
/// <param name="Targets">Everything the held book can aim at and that is in the sky at the time.</param>
/// <param name="Selected">The target the pointer lies on, or null when it has no position to point at.</param>
/// <param name="TotalDays">The world time shown, forecast included.</param>
public sealed record AstrolabeStarMap(
    IReadOnlyList<AstrolabeTarget> Targets,
    AstrolabeTarget? Selected,
    double TotalDays,
    double LocalSiderealDeg,
    EquatorialCoordinates Sun);

/// <summary>
/// Paints the face of the astrolabe in the two layers the real one has: the plate, engraved for one
/// latitude, and the star map that turns over it.
/// </summary>
/// <remarks>
/// Free of the game's API, like <see cref="StarPlatePainter"/>, so a dial can be produced and looked
/// at without a running client.
/// </remarks>
public static class AstrolabeDialPainter
{
    /// <summary>The plate's edge, as a fraction of half the picture. The rest is the brass rim.</summary>
    private const double PlateFraction = 0.82;

    private const int AltitudeStepDeg = 10;
    private const int EclipticSteps = 72;
    private const double FullTurn = Math.PI * 2.0;

    private static readonly Color Brass = new(0.60, 0.42, 0.17);
    private static readonly Color BrassDark = new(0.24, 0.16, 0.07);
    private static readonly Color BrassLight = new(0.95, 0.79, 0.46);
    private static readonly Color Ground = new(0.17, 0.12, 0.08);
    private static readonly Color Sky = new(0.10, 0.20, 0.36);
    private static readonly Color Engraving = new(0.50, 0.68, 0.90, 0.55);
    private static readonly Color MapFaint = new(0.95, 0.74, 0.38, 0.45);
    private static readonly Color MapBright = new(1.0, 0.97, 0.88);
    private static readonly Color SunGold = new(1.0, 0.84, 0.25);
    private static readonly Color Drift = new(1.0, 0.50, 0.36, 0.9);

    /// <param name="projection">Null for a blank, which has a rim and nothing engraved inside it.</param>
    /// <param name="engraved">How much of the engraving is done, from 0 to 1, while a plate is being cut.</param>
    /// <param name="observerLatitudeDeg">Draws the horizon where the observer stands, when it is not the plate's own.</param>
    public static void PaintPlate(
        Context context,
        int size,
        AstrolabeProjection? projection,
        double engraved,
        double? observerLatitudeDeg,
        string fontName)
    {
        ArgumentNullException.ThrowIfNull(context);
        Clear(context);
        Centre(context, size);
        var radius = size / 2.0;
        var plate = radius * PlateFraction;

        Disc(context, radius * 0.985, BrassDark);
        Disc(context, radius * 0.965, Brass);
        Disc(context, plate * 1.015, BrassDark);
        Disc(context, plate, Ground);
        PaintRimMarks(context, radius, plate, projection, fontName);

        if (projection is null || engraved <= 0)
        {
            context.Restore();
            return;
        }

        context.Save();
        context.Arc(0, 0, plate, 0, FullTurn);
        context.Clip();

        var horizon = projection.AltitudeCircle(0);
        if (engraved >= 1)
        {
            Circle(context, horizon, plate);
            context.SetSourceColor(Sky);
            context.Fill();
        }

        // The horizon is cut first and the smaller circles after it, up to the overhead point.
        var circles = 90 / AltitudeStepDeg;
        var cut = (int)Math.Ceiling(Math.Min(1.0, engraved) * circles);
        context.SetSourceColor(Engraving);
        for (var i = 1; i < cut; i++)
        {
            Circle(context, projection.AltitudeCircle(i * AltitudeStepDeg), plate);
            context.LineWidth = Math.Max(0.8, size * (i % 3 == 0 ? 0.0032 : 0.0018));
            context.Stroke();
        }

        context.SetSourceRGBA(BrassLight.R, BrassLight.G, BrassLight.B, 0.35);
        context.LineWidth = Math.Max(0.8, size * 0.002);
        Circle(context, projection.DeclinationCircle(0), plate);
        context.Stroke();
        context.MoveTo(0, -plate);
        context.LineTo(0, plate);
        context.Stroke();

        Circle(context, horizon, plate);
        context.SetSourceColor(BrassLight);
        context.LineWidth = Math.Max(1.5, size * 0.006);
        context.Stroke();

        if (observerLatitudeDeg is { } latitude)
        {
            Circle(context, projection.HorizonAt(latitude), plate);
            context.SetSourceColor(Drift);
            context.LineWidth = Math.Max(1.2, size * 0.004);
            context.SetDash([size * 0.018, size * 0.012], 0);
            context.Stroke();
            context.SetDash([], 0);
        }

        context.Restore();
        context.Restore();
    }

    public static void PaintStarMap(Context context, int size, AstrolabeProjection projection, AstrolabeStarMap map)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(projection);
        ArgumentNullException.ThrowIfNull(map);
        Clear(context);
        Centre(context, size);
        var radius = size / 2.0;
        var plate = radius * PlateFraction;
        context.LineCap = LineCap.Round;

        context.Save();
        context.Arc(0, 0, plate, 0, FullTurn);
        context.Clip();

        PaintEcliptic(context, size, plate, projection, map.LocalSiderealDeg);
        foreach (var target in map.Targets)
        {
            if (!ReferenceEquals(target, map.Selected))
            {
                PaintTarget(context, size, plate, projection, map, target, selected: false);
            }
        }

        var sun = projection.Project(map.Sun, map.LocalSiderealDeg);
        Dot(context, sun, plate, size * 0.026, new Color(SunGold.R, SunGold.G, SunGold.B, 0.3));
        Dot(context, sun, plate, size * 0.016, SunGold);

        context.Restore();

        // The pointer goes under the figure it points at, or it hides the thing being looked for.
        if (map.Selected is not null)
        {
            var point = projection.Project(map.Selected.Ephemeris.PositionAt(map.TotalDays), map.LocalSiderealDeg);
            PaintRule(context, size, radius, plate, point);

            context.Save();
            context.Arc(0, 0, plate, 0, FullTurn);
            context.Clip();
            PaintTarget(context, size, plate, projection, map, map.Selected, selected: true);
            context.Restore();
        }

        Dot(context, default, plate, size * 0.016, BrassDark);
        Dot(context, default, plate, size * 0.011, BrassLight);
        context.Restore();
    }

    private static void PaintTarget(
        Context context,
        int size,
        double plate,
        AstrolabeProjection projection,
        AstrolabeStarMap map,
        AstrolabeTarget target,
        bool selected)
    {
        var color = selected ? MapBright : MapFaint;
        var dot = size * (selected ? 0.0058 : 0.0032);
        if (target.Figure.Count == 0)
        {
            Dot(
                context,
                projection.Project(target.Ephemeris.PositionAt(map.TotalDays), map.LocalSiderealDeg),
                plate,
                selected ? size * 0.013 : size * 0.009,
                color);
            return;
        }

        context.SetSourceColor(color);
        context.LineWidth = Math.Max(0.8, size * (selected ? 0.0038 : 0.0020));
        foreach (var line in target.Figure)
        {
            var start = projection.Project(line.Start, map.LocalSiderealDeg);
            var end = projection.Project(line.End, map.LocalSiderealDeg);
            context.MoveTo(start.X * plate, start.Y * plate);
            context.LineTo(end.X * plate, end.Y * plate);
        }

        context.Stroke();
        foreach (var star in target.Figure.SelectMany(line => new[] { line.Start, line.End }).Distinct())
        {
            var point = projection.Project(star, map.LocalSiderealDeg);
            context.NewSubPath();
            context.Arc(point.X * plate, point.Y * plate, dot, 0, FullTurn);
        }

        context.Fill();
    }

    /// <summary>The sun's road round the year, which is the off-centre ring every star map carries.</summary>
    private static void PaintEcliptic(
        Context context,
        int size,
        double plate,
        AstrolabeProjection projection,
        double localSiderealDeg)
    {
        for (var i = 0; i <= EclipticSteps; i++)
        {
            var point = projection.Project(
                CelestialMath.EclipticToEquatorial(i * 360.0 / EclipticSteps, 0.0),
                localSiderealDeg);
            context.LineTo(point.X * plate, point.Y * plate);
        }

        context.SetSourceRGBA(BrassLight.R, BrassLight.G, BrassLight.B, 0.7);
        context.LineWidth = Math.Max(1.0, size * 0.005);
        context.Stroke();
    }

    /// <summary>
    /// The pointer, from the pole through the target to the rim. A target too far south for the
    /// plate is marked with an open ring where its direction leaves the edge.
    /// </summary>
    private static void PaintRule(Context context, int size, double radius, double plate, PlatePoint point)
    {
        if (point.Radius < 1e-6)
        {
            return;
        }

        var x = point.X / point.Radius;
        var y = point.Y / point.Radius;
        var tip = plate + ((radius - plate) * 0.42);
        context.MoveTo(-x * plate * 0.16, -y * plate * 0.16);
        context.LineTo(x * tip, y * tip);
        context.SetSourceRGBA(BrassDark.R, BrassDark.G, BrassDark.B, 0.8);
        context.LineWidth = size * 0.011;
        context.StrokePreserve();
        context.SetSourceRGBA(BrassLight.R, BrassLight.G, BrassLight.B, 0.85);
        context.LineWidth = size * 0.005;
        context.Stroke();

        if (!point.IsOnPlate)
        {
            var edge = point.ClampedToEdge();
            context.Arc(edge.X * plate, edge.Y * plate, size * 0.018, 0, FullTurn);
            context.SetSourceColor(BrassDark);
            context.FillPreserve();
            context.SetSourceColor(MapBright);
            context.LineWidth = size * 0.005;
            context.Stroke();
        }
    }

    private static void PaintRimMarks(
        Context context,
        double radius,
        double plate,
        AstrolabeProjection? projection,
        string fontName)
    {
        var band = radius - plate;
        context.SetSourceColor(BrassDark);
        for (var i = 0; i < 72; i++)
        {
            // The compass letters stand in for the marks at the four quarters.
            if (projection is not null && i % 18 == 0)
            {
                continue;
            }

            var angle = i * FullTurn / 72;
            var length = band * (i % 6 == 0 ? 0.34 : 0.18);
            context.MoveTo(Math.Sin(angle) * (plate * 1.015), -Math.Cos(angle) * (plate * 1.015));
            context.LineTo(Math.Sin(angle) * ((plate * 1.015) + length), -Math.Cos(angle) * ((plate * 1.015) + length));
            context.LineWidth = Math.Max(0.8, radius * (i % 6 == 0 ? 0.010 : 0.005));
            context.Stroke();
        }

        if (projection is null)
        {
            return;
        }

        context.SelectFontFace(fontName, FontSlant.Normal, FontWeight.Bold);
        context.SetFontSize(band * 0.56);
        for (var i = 0; i < 4; i++)
        {
            var letter = projection.RimLetters[i];
            var extents = context.TextExtents(letter);
            var distance = plate + (band * 0.47);
            var angle = i * FullTurn / 4;
            context.MoveTo(
                (Math.Sin(angle) * distance) - (extents.Width / 2) - extents.XBearing,
                (-Math.Cos(angle) * distance) - (extents.Height / 2) - extents.YBearing);
            context.ShowText(letter);
            context.NewPath();
        }
    }

    private static void Clear(Context context)
    {
        context.Operator = Operator.Source;
        context.SetSourceRGBA(0, 0, 0, 0);
        context.Paint();
        context.Operator = Operator.Over;
    }

    private static void Centre(Context context, int size)
    {
        context.Save();
        context.Translate(size / 2.0, size / 2.0);
    }

    private static void Disc(Context context, double radius, Color color)
    {
        context.Arc(0, 0, radius, 0, FullTurn);
        context.SetSourceColor(color);
        context.Fill();
    }

    private static void Dot(Context context, PlatePoint point, double plate, double radius, Color color)
    {
        context.Arc(point.X * plate, point.Y * plate, radius, 0, FullTurn);
        context.SetSourceColor(color);
        context.Fill();
    }

    private static void Circle(Context context, PlateCircle circle, double plate)
    {
        context.NewPath();
        context.Arc(0, circle.CentreY * plate, circle.Radius * plate, 0, FullTurn);
    }

    private static void SetSourceColor(this Context context, Color color)
        => context.SetSourceRGBA(color.R, color.G, color.B, color.A);

    /// <summary>A brass pointer, straight up in its own square so it can be turned to any bearing.</summary>
    public static void PaintSkyArrow(Context context, int size)
    {
        context.MoveTo(size * 0.50, size * 0.08);
        context.LineTo(size * 0.86, size * 0.84);
        context.LineTo(size * 0.50, size * 0.66);
        context.LineTo(size * 0.14, size * 0.84);
        context.ClosePath();
        context.LineJoin = LineJoin.Round;
        context.SetSourceColor(BrassLight);
        context.FillPreserve();
        context.SetSourceColor(BrassDark);
        context.LineWidth = size * 0.06;
        context.Stroke();
    }

    /// <summary>An open ring, so the star it is on stays visible through it.</summary>
    public static void PaintSkyRing(Context context, int size)
    {
        foreach (var (colour, width) in new[] { (BrassDark, 0.11), (BrassLight, 0.055) })
        {
            context.Arc(size / 2.0, size / 2.0, size * 0.4, 0, Math.PI * 2.0);
            context.SetSourceColor(colour);
            context.LineWidth = size * width;
            context.Stroke();
        }
    }
}
