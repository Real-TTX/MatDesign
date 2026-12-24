// MatUi's Razor helpers (MatUi.Razor): the markup of the toolkit for the .NET apps, drawn on the server. Generic: no app, no host in it.
using System.Net;
using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace MatUi.Razor;

/// <summary>
/// The one code base of a table (MatDesign TABLE-01 .. TABLE-04): <c>&lt;mat-table caption="Benutzer"&gt;&lt;thead&gt;...&lt;/thead&gt;&lt;tbody&gt;...&lt;/tbody&gt;&lt;/mat-table&gt;</c>.
/// It draws the wrapper and the caption that screen readers read; every <c>td</c> carries <c>data-label</c> (on a phone a row becomes a card).
/// The attributes the page gives the element are the wrapper's, a <c>class</c> beside the toolkit's.
/// </summary>
[HtmlTargetElement("mat-table")]
public sealed class TableTagHelper : TagHelper
{
    [HtmlAttributeName("caption")] public string Caption { get; set; } = string.Empty;

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = "div";
        var own = output.Attributes["class"]?.Value;
        output.Attributes.SetAttribute("class", own is null ? "mat-table-wrap" : new HtmlFormattableString("mat-table-wrap {0}", own));
        output.PreContent.SetHtmlContent($"<table class=\"mat-table\"><caption class=\"mat-sr-only\">{WebUtility.HtmlEncode(Caption)}</caption>");
        output.PostContent.SetHtmlContent("</table>");
    }
}
