// Plain C#, only System.
using System.Globalization;

namespace MatDesktop;

/// <summary>A colour as a wheel shows it.</summary>
/// <param name="Hue">0 to 360.</param>
/// <param name="Saturation">0 to 1.</param>
/// <param name="Light">0 to 1.</param>
public readonly record struct MatHsv(double Hue, double Saturation, double Light)
{
    /// <summary>"#ff5470", "ff5470" or "#f57" as "#ff5470"; null for anything else.</summary>
    public static string? Hex(string? text)
    {
        var digits = (text ?? "").Trim().TrimStart('#');
        if (digits.Length == 3)
        {
            digits = string.Concat(digits.Select(digit => $"{digit}{digit}"));
        }

        return digits.Length == 6 && digits.All(char.IsAsciiHexDigit) ? "#" + digits.ToLowerInvariant() : null;
    }

    /// <summary>The colour of six digits.</summary>
    /// <param name="hex">As <see cref="Hex"/> gives it.</param>
    /// <param name="hue">A grey has none: the wheel keeps this one.</param>
    public static MatHsv From(string hex, double hue = 0)
    {
        ArgumentNullException.ThrowIfNull(hex);
        var (r, g, b) = Parts(hex);
        var (max, min) = (Math.Max(r, Math.Max(g, b)), Math.Min(r, Math.Min(g, b)));
        var d = max - min;
        if (d > 0)
        {
            hue = 60 * (max == r ? ((g - b) / d + 6) % 6 : max == g ? (b - r) / d + 2 : (r - g) / d + 4);
        }

        return new MatHsv(hue, max == 0 ? 0 : d / max, max / 255);
    }

    /// <summary>"#ff5470".</summary>
    public string ToHex()
    {
        var (h, s, v) = this;
        int Part(double n)
        {
            var k = (n + h / 60) % 6;
            return (int)Math.Floor(255 * (v - v * s * Math.Max(0, Math.Min(k, Math.Min(4 - k, 1)))) + 0.5);
        }

        return $"#{Part(5):x2}{Part(3):x2}{Part(1):x2}";
    }

    /// <summary>Red, green and blue of <see cref="Hex"/>, 0 to 255.</summary>
    internal static (double R, double G, double B) Parts(string hex)
    {
        double Part(int at) => int.Parse(hex.AsSpan(at, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        return (Part(1), Part(3), Part(5));
    }
}
