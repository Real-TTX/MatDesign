// Plain C#, only System.
using System.Text.Json;

namespace MatDesktop;

/// <summary>A colour of a gradient and its place, 0 to 1.</summary>
public sealed record MatGradientStop(double Offset, string Color);

/// <summary>A straight gradient with two to <see cref="Most"/> colours.</summary>
/// <param name="Angle">As CSS counts it: 0 goes up, 90 to the right.</param>
/// <param name="Stops">In any order.</param>
public sealed record MatGradient(double Angle, IReadOnlyList<MatGradientStop> Stops)
{
    /// <summary>Fewer colours are no gradient.</summary>
    public const int Least = 2;

    /// <summary>More have no use.</summary>
    public const int Most = 5;

    /// <summary>Reads <c>{ angle, stops: [{ offset, color }] }</c>; null when that is none.</summary>
    public static MatGradient? Read(JsonElement value)
    {
        if (value.ValueKind != JsonValueKind.Object || !value.TryGetProperty("stops", out var list) || list.ValueKind != JsonValueKind.Array)
        {
            return null;
        }

        var stops = new List<MatGradientStop>();
        foreach (var stop in list.EnumerateArray())
        {
            if (stop.ValueKind != JsonValueKind.Object || !stop.TryGetProperty("offset", out var offset) || !offset.TryGetDouble(out var place)
                || !stop.TryGetProperty("color", out var color) || MatHsv.Hex(color.ValueKind == JsonValueKind.String ? color.GetString() : null) is not { } hex)
            {
                return null;
            }

            stops.Add(new MatGradientStop(place, hex));
        }

        return stops.Count < Least ? null : new MatGradient(value.TryGetProperty("angle", out var angle) && angle.TryGetDouble(out var degrees) ? degrees : 0, stops);
    }

    /// <summary>From one colour: a lighter one of it to a darker one.</summary>
    public static MatGradient From(string hex)
    {
        ArgumentNullException.ThrowIfNull(hex);
        var (r, g, b) = MatHsv.Parts(hex);
        return new MatGradient(135, [new(0, Write(r + (255 - r) * 0.45, g + (255 - g) * 0.45, b + (255 - b) * 0.45)), new(1, Write(r * 0.55, g * 0.55, b * 0.55))]);
    }

    /// <summary>What it has at a place: the colour of a stop that is put there.</summary>
    public string ColorAt(double offset)
    {
        var sorted = Stops.OrderBy(stop => stop.Offset).ToList();
        if (offset <= sorted[0].Offset)
        {
            return sorted[0].Color;
        }

        for (var i = 1; i < sorted.Count; i++)
        {
            if (offset > sorted[i].Offset)
            {
                continue;
            }

            var (from, to) = (sorted[i - 1], sorted[i]);
            var t = (offset - from.Offset) / Math.Max(0.0001, to.Offset - from.Offset);
            var (a, b) = (MatHsv.Parts(from.Color), MatHsv.Parts(to.Color));
            return Write(a.R + (b.R - a.R) * t, a.G + (b.G - a.G) * t, a.B + (b.B - a.B) * t);
        }

        return sorted[^1].Color;
    }

    private static string Write(double r, double g, double b)
    {
        static int Part(double value) => (int)Math.Clamp(Math.Floor(value + 0.5), 0, 255);
        return $"#{Part(r):x2}{Part(g):x2}{Part(b):x2}";
    }
}
