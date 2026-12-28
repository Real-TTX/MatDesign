// Plain C#, only System: the core of a program can read these from what a page or a server sends.
using System.Globalization;
using System.Text.Json;

namespace MatDesktop;

/// <summary>One of several things to choose from.</summary>
/// <param name="Value">What it is called when it is chosen.</param>
/// <param name="Text">Its words.</param>
/// <param name="Icon">An icon of the sprite.</param>
/// <param name="Group">The heading it stands under, in a list.</param>
/// <param name="Swatch">In a form: white, back or none.</param>
/// <param name="Detail">A second line: the size of a <paramref name="Shape"/>.</param>
/// <param name="Shape">Of a size: wide, square or tall.</param>
/// <param name="Picture">The name of a picture the program has (<see cref="MatFormView.Pictures"/>).</param>
/// <param name="Outline">A shape as the data of a path on a grid of 24 × 24.</param>
public sealed record MatChoice(string Value, string Text, string? Icon = null, string? Group = null, string? Swatch = null, string? Detail = null, string? Shape = null, string? Picture = null, string? Outline = null);

/// <summary>Colours that belong together, under a heading.</summary>
public sealed record MatColorSet(string Text, IReadOnlyList<string> Colors);

/// <summary>A gradient with a name, ready to take.</summary>
public sealed record MatGradientChoice(string Text, double Angle, IReadOnlyList<MatGradientStop> Stops);

/// <summary>A field of a form (<see cref="MatForm"/>), or an option in a bar. What stands in it is not here but in <see cref="MatFormState"/>, so a form is drawn once and then only filled.</summary>
/// <param name="Kind">In a bar and a form: slider, number, choice, list, toggle, button, hint; in a form also switch, colour, paint (the same, open), text, lines (the same with room for several), steps, sizes, anchor, note, keys, date, heading, buttons, tiles and pick. A program adds its own.</param>
/// <param name="Label">Its words.</param>
/// <param name="Key">What it is called when somebody changes it.</param>
/// <param name="Min">Of a number.</param>
/// <param name="Max">Of a number.</param>
/// <param name="Step">Of a number.</param>
/// <param name="Unit">Written behind it.</param>
/// <param name="Times">What a slider writes is the value times this.</param>
/// <param name="Power">1: the value grows evenly with the slider; above 1 it grows faster.</param>
/// <param name="Icon">An icon of the sprite.</param>
/// <param name="Options">What there is to choose from.</param>
/// <param name="Digits">After the point.</param>
/// <param name="Signed">A plus is written too.</param>
/// <param name="Pair">Stands beside the next one that has it.</param>
/// <param name="Placeholder">In an empty field of text, or in the search of a pick.</param>
/// <param name="Most">So many letters.</param>
/// <param name="Title">A name for a screen reader where the label is not enough.</param>
/// <param name="Groups">Of a list of shortcuts.</param>
/// <param name="Exact">The number of a slider can be typed.</param>
/// <param name="Columns">Of buttons and tiles; 0 puts one after the other, as they fit.</param>
/// <param name="None">A colour or a day may be none, and what that is called.</param>
/// <param name="Sets">Colours to choose from.</param>
/// <param name="Gradients">A colour may be a gradient; the ready ones, perhaps none.</param>
/// <param name="Takes">A colour can be taken from the screen.</param>
public sealed record MatField(string Kind, string Label = "", string Key = "", double Min = 0, double Max = 0, double Step = 1, string Unit = "", double Times = 1, double Power = 1, string? Icon = null, IReadOnlyList<MatChoice>? Options = null,
    int Digits = 0, bool Signed = false, bool Pair = false, string? Placeholder = null, int Most = 120, string? Title = null, IReadOnlyList<MatKeyGroup>? Groups = null, bool Exact = false, int Columns = 0, string? None = null,
    IReadOnlyList<MatColorSet>? Sets = null, IReadOnlyList<MatGradientChoice>? Gradients = null, bool Takes = false)
{
    /// <summary>The value at a place of the slider, 0 to 1.</summary>
    public double ValueAt(double place) => Fit(Min + (Max - Min) * Math.Pow(Math.Clamp(place, 0, 1), Power));

    /// <summary>The place of a value on the slider, 0 to 1.</summary>
    public double PlaceOf(double value) => Math.Pow(Math.Clamp((value - Min) / (Max - Min), 0, 1), 1 / Power);

    /// <summary>In its limits, and on one of its steps.</summary>
    public double Fit(double value) => Math.Clamp(Math.Round(Math.Round(value / Step, MidpointRounding.AwayFromZero) * Step, 6), Min, Max);

    /// <summary>"24 px", "80 %", "+12°", "−5", "1.25".</summary>
    public string Write(double value)
    {
        var by = Math.Pow(10, Digits);
        var size = Math.Round(Math.Round(Math.Abs(value * Times) * by, 6), MidpointRounding.AwayFromZero) / by;
        return (size == 0 ? "" : value < 0 ? "−" : Signed ? "+" : "") + size.ToString("F" + Digits, CultureInfo.InvariantCulture) + (Unit is "" or "°" ? Unit : " " + Unit);
    }

    /// <summary>It can be drawn: a slider needs a way, a list something to choose. What a page sends may be anything.</summary>
    public bool IsWhole => Kind switch
    {
        "slider" or "number" => Key.Length > 0 && Max > Min && Step > 0 && Power > 0,
        "choice" or "list" or "font" or "steps" or "sizes" or "curve" or "buttons" or "tiles" or "pick" => Key.Length > 0 && Options is { Count: > 0 } && !Options.Contains(null!),
        "anchor" => Key.Length > 0 && Options is { Count: 9 } && !Options.Contains(null!),
        "keys" => Groups is not null && Groups.All(group => group?.Rows.Contains(null!) == false),
        "hint" or "heading" or "histogram" => true,
        _ => Key.Length > 0,
    };
}

/// <summary>A button at the foot of a form.</summary>
/// <param name="Id">What it is called when it is pressed.</param>
/// <param name="Text">Its words.</param>
/// <param name="Look">"main", "danger" or null.</param>
public sealed record MatFormButton(string Id, string Text, string? Look = null);

/// <summary>A form somebody else describes: a page, a server, a table of the program. <see cref="MatFormView"/> draws it.</summary>
/// <param name="Id">Never comes back for another form.</param>
/// <param name="Kind">What it is for; the program decides by it where it stands.</param>
/// <param name="Title">Its heading.</param>
/// <param name="Icon">An icon of the sprite.</param>
/// <param name="Wide">It needs more room than others.</param>
/// <param name="Fields">What it asks.</param>
/// <param name="Buttons">What can be done with it.</param>
public sealed record MatForm(string Id, string Kind, string Title, string Icon, bool Wide, IReadOnlyList<MatField> Fields, IReadOnlyList<MatFormButton> Buttons);

/// <summary>What stands in a form.</summary>
/// <param name="Id">Of the form.</param>
/// <param name="Values">By the keys of the fields.</param>
/// <param name="Hidden">The keys of the fields that have no use now.</param>
/// <param name="Problem">Why it could not be done; empty when there is nothing to say.</param>
/// <param name="Busy">It is being done.</param>
/// <param name="Off">The keys of the fields nobody can change now; null for none.</param>
public sealed record MatFormState(string Id, IReadOnlyDictionary<string, JsonElement> Values, IReadOnlyList<string> Hidden, string Problem = "", bool Busy = false, IReadOnlyList<string>? Off = null);

/// <summary>A part of the list of shortcuts.</summary>
public sealed record MatKeyGroup(string Text, IReadOnlyList<MatKeyRow> Rows);

/// <summary>What a shortcut does, and its keys.</summary>
public sealed record MatKeyRow(string Text, string Keys);
