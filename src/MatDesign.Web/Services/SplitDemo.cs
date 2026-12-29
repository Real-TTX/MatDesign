using System.Globalization;
using System.Text.Encodings.Web;
using MatDesign.Web.Pages;

namespace MatDesign.Web.Services;

/// <summary>
/// The preview of an item of the sample app beside its list (LIST-20): one piece of HTML that the server draws in three places from the same code, the way an app would: into the page when the address
/// has <c>?sel=</c>, as the answer of <c>GET /api/demo/preview?item=</c> that the script puts into the preview, and into the examples of the catalogue. It is read only: links and one button that prints.
/// </summary>
public static class SplitDemo
{
    private static string E(string text) => HtmlEncoder.Default.Encode(text);

    private static string Day(DateOnly date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static string I(string name) => ComponentCatalog.Icon(name);

    /// <summary>The header, the actions, the content and the facts of an item. <paramref name="open"/> is its own page, <paramref name="pane"/> the id of the preview (what the button Print prints).</summary>
    public static string Fragment(PreviewModel.Sample item, string open, string pane)
        => $"""
            <header class="mat-split__head">
              <h2 class="mat-split__title">{E(item.Name)}</h2>
              <a class="mat-btn mat-btn--ghost mat-btn--icon mat-split__open" href="{E(open)}" aria-label="Open on its own page" data-tip="Open on its own page" data-tip-place="below" data-tip-align="end">{I("external")}</a>
              <button type="button" class="mat-btn mat-btn--ghost mat-btn--icon" data-split-close aria-label="Close the preview" data-tip="Close the preview" data-tip-place="below" data-tip-align="end">{I("x")}</button>
            </header>
            <div class="mat-split__actions">
              <a class="mat-btn mat-btn--secondary mat-btn--sm" href="{E(open)}">{I("edit")}<span>Edit</span></a>
              <button type="button" class="mat-btn mat-btn--secondary mat-btn--sm" data-print="#{E(pane)}">{I("print")}<span>Print</span></button>
            </div>
            <div class="mat-split__body mat-stack">
              <p>{E(item.Name)} belongs to {E(item.Detail)}. It was added on {Day(item.Date)} and is kept for ten years.</p>
              <h3>History</h3>
              <ol class="mat-timeline">
                <li class="mat-timeline__{E(item.Tone)}"><span class="mat-timeline__time">{Day(item.Date.AddDays(3))}</span><strong>{E(item.Status)}</strong></li>
                <li><span class="mat-timeline__time">{Day(item.Date.AddDays(1))}</span><strong>Read</strong>, 4 pages.</li>
                <li><span class="mat-timeline__time">{Day(item.Date)}</span><strong>Added</strong> by Alex Morgan.</li>
              </ol>
            </div>
            <div class="mat-split__side">
              <dl class="mat-kv">
                <dt>Status</dt><dd><span class="mat-pill mat-pill--{E(item.Tone)}">{E(item.Status)}</span></dd>
                <dt>Category</dt><dd>{E(item.Detail)}</dd>
                <dt>Size</dt><dd class="mat-mono">{E(PreviewModel.Size(item.Size))}</dd>
              </dl>
            </div>
            """;

    /// <summary>The item that <paramref name="key"/> names, or null.</summary>
    public static PreviewModel.Sample? Find(string? key) => PreviewModel.Samples.FirstOrDefault(s => s.Key == key);

    /// <summary>What the query of the sample app says about its look, so that the own page of an item looks like the list it was opened from.</summary>
    private static readonly string[] Kept = ["app", "theme", "accent", "scheme", "look", "switcher", "menus", "tenants", "groupaction"];

    /// <summary>The own page of an item in the sample app.</summary>
    public static string OpenHref(IQueryCollection query)
        => "/Preview?" + string.Concat(Kept.Where(k => query[k].ToString().Length > 0).Select(k => $"{k}={UrlEncoder.Default.Encode(query[k].ToString())}&")) + "view=form";

    public static void MapSplitDemo(this RouteGroupBuilder api)
        => api.MapGet("/demo/preview", (HttpContext http, string? item, string? pane) => Find(item) is { } sample
            ? Results.Content(Fragment(sample, OpenHref(http.Request.Query), pane is "sample-preview" or "sp-table" or "sp-rows" ? pane : "sample-preview"), "text/html; charset=utf-8")
            : Results.NotFound());
}
