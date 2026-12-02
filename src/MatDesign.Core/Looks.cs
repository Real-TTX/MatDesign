namespace MatDesign.Core;

/// <summary>A look of the toolkit (<c>COLOR-12</c>): <c>data-look</c> on <c>&lt;html&gt;</c>, opt-in, chosen by the app.</summary>
/// <param name="Id">The value of <c>data-look</c>.</param>
/// <param name="Name">What the site calls it.</param>
/// <param name="Summary">What it changes, in one sentence.</param>
public sealed record Look(string Id, string Name, string Summary);

/// <summary>
/// The looks of <c>matui.tokens.css</c> (section "Looks") and <c>matui.dialogs.css</c> (its last section). Without <c>data-look</c>, with <c>standard</c>
/// or with any other value an app has the flat standard look.
/// </summary>
public static class Looks
{
    public static IReadOnlyList<Look> All { get; } =
    [
        new("depth", "Depth", "The page and the menu in zinc grey, cards on a soft shadow, the main button on a shadow of the accent, larger radii."),
        new("airy", "Airy", "Depth on a page tinted with the accent and a glow behind the menu, with no line beside the menu, under the header bar or around a card, and filled fields."),
    ];

    public static bool IsKnown(string? id) => All.Any(l => l.Id == id);

    /// <summary>The id of a known look, else null (the standard look).</summary>
    public static string? Normalize(string? id) => IsKnown(id) ? id : null;
}
