// MatUi's Razor helpers (MatUi.Razor): the markup of the toolkit for the .NET apps, drawn on the server. Generic: no app, no host in it.
using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace MatUi.Razor;

/// <summary>What a page gives a tag helper, as the helpers take it (docs/RAZOR.md, "Attributes that are not given").</summary>
internal static class Given
{
    /// <summary>
    /// The text of an attribute, null when there is none: Razor hands the null of <c>hint="@(x ? "…" : null)"</c> on as an empty text, so an empty text counts as
    /// not given. <c>RazorKitTests</c> hold every attribute of the helpers to that, except those whose empty text says something.
    /// </summary>
    public static string? Text(string? value) => string.IsNullOrEmpty(value) ? null : value;

    /// <summary>Gives the element the class of the toolkit, and beside it the one the page gave it.</summary>
    public static void Class(TagHelperOutput output, string toolkit)
    {
        var own = output.Attributes["class"]?.Value;
        output.Attributes.SetAttribute("class", own is null ? toolkit : new HtmlFormattableString("{0} {1}", toolkit, own));
    }
}
