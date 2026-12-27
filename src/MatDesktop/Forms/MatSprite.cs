using System.Globalization;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using Avalonia;
using Avalonia.Media;

namespace MatDesktop;

/// <summary>Icons of an SVG sprite as shapes of <see cref="MatIcon"/>: what a page or a server names in its menus is there, also when a later one has icons this copy does not know.</summary>
public static partial class MatSprite
{
    /// <summary>Adds the symbols of a sprite that the application does not have yet.</summary>
    /// <param name="svg">The file.</param>
    /// <param name="prefix">What the ids of the symbols begin with.</param>
    public static void Add(Stream svg, string prefix = "mat-i-")
    {
        foreach (var symbol in XDocument.Load(svg).Descendants().Where(item => item.Name.LocalName == "symbol"))
        {
            Add(((string?)symbol.Attribute("id"))?.Replace(prefix, string.Empty, StringComparison.Ordinal), symbol);
        }
    }

    /// <summary>Adds one icon: <c>&lt;path d="…"/&gt;&lt;circle …/&gt;</c>.</summary>
    /// <returns>False for something that is no icon.</returns>
    public static bool Add(string name, string shapes)
    {
        // what comes from elsewhere has no entities and loads nothing
        var settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null };
        try
        {
            using var reader = XmlReader.Create(new StringReader($"<symbol>{shapes}</symbol>"), settings);
            return Add(name, XElement.Load(reader));
        }
        catch (XmlException)
        {
            return false;
        }
    }

    private static bool Add(string? name, XElement symbol)
    {
        if (Application.Current is not { } application || string.IsNullOrEmpty(name))
        {
            return false;
        }

        var key = "MatIcon." + name;
        if (application.TryGetResource(key, null, out _))
        {
            return true;
        }

        try
        {
            var (line, inside) = (Shapes(symbol, isFilled: false), Shapes(symbol, isFilled: true));
            if (line is null && inside is null)
            {
                return false;
            }

            application.Resources[key] = line ?? new StreamGeometry();
            if (inside is not null)
            {
                application.Resources[key + ".Fill"] = inside;
            }

            return true;
        }
        catch (Exception exception) when (exception is FormatException or InvalidDataException or ArgumentException)
        {
            // a shape nobody knows yet: the entry stands there without its icon
            return false;
        }
    }

    private static StreamGeometry? Shapes(XElement symbol, bool isFilled)
    {
        var data = string.Join(' ', symbol.Descendants().Where(item => IsFilled(item) == isFilled).Select(DataOf).OfType<string>());
        return data.Length > 0 ? StreamGeometry.Parse(data) : null;
    }

    /// <summary>The shapes of an icon become one. A path that begins with "m 5 9 3 3" would then go on where the one before it ended.</summary>
    internal static string Alone(string way) => Beginning().Replace(way, match => $"M{match.Groups[1].Value},{match.Groups[2].Value}{(match.Groups[3].Success ? " l" : " ")}", 1);

    [GeneratedRegex(@"^\s*m\s*([+-]?(?:\d+\.?\d*|\.\d+))[\s,]*([+-]?(?:\d+\.?\d*|\.\d+))[\s,]*(?=([\d.+-])?)")]
    private static partial Regex Beginning();

    private static bool IsFilled(XElement shape) => shape.AncestorsAndSelf().Select(item => (string?)item.Attribute("fill")).FirstOrDefault(fill => fill is not null) is { } first && first != "none";

    private static string? DataOf(XElement shape)
    {
        double Of(string name, double other = 0) => shape.Attribute(name) is { } value ? double.Parse(value.Value, CultureInfo.InvariantCulture) : other;
        static string Write(FormattableString text) => FormattableString.Invariant(text);
        static string Round(double x, double y, double across, double down) => Write($"M{x - across},{y} a{across},{down} 0 1,0 {2 * across},0 a{across},{down} 0 1,0 {-2 * across},0 z");
        switch (shape.Name.LocalName)
        {
            case "path":
                return (string?)shape.Attribute("d") is { } way ? Alone(way) : null;
            case "line":
                return Write($"M{Of("x1")},{Of("y1")} L{Of("x2")},{Of("y2")}");
            case "polyline":
                return "M" + (string?)shape.Attribute("points");
            case "polygon":
                return "M" + (string?)shape.Attribute("points") + " z";
            case "circle":
                return Round(Of("cx"), Of("cy"), Of("r"), Of("r"));
            case "ellipse":
                return Round(Of("cx"), Of("cy"), Of("rx"), Of("ry"));
            case "rect":
                var (x, y, width, height, r) = (Of("x"), Of("y"), Of("width"), Of("height"), Of("rx", Of("ry")));
                return Write($"M{x + r},{y} h{width - 2 * r} a{r},{r} 0 0,1 {r},{r} v{height - 2 * r} a{r},{r} 0 0,1 {-r},{r} h{2 * r - width} a{r},{r} 0 0,1 {-r},{-r} v{2 * r - height} a{r},{r} 0 0,1 {r},{-r} z");
            default:
                return null;
        }
    }
}
