using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace MatDesktop;

/// <summary>
/// What stands in place of a list that has nothing yet (LIST-07): an icon in a soft circle, a heading, one sentence that says what to do, and the button that does it. A search that finds
/// nothing is not one: the table says it (<c>MatTable.EmptyText</c>).
/// </summary>
public sealed class MatEmptyState : StackPanel
{
    private readonly TextBlock _title = new() { HorizontalAlignment = HorizontalAlignment.Center, TextAlignment = TextAlignment.Center };

    /// <summary>An empty state of an icon of the sprite, a heading, a sentence and a button (optional).</summary>
    public MatEmptyState(string icon, string title, string text, Button? action = null)
    {
        Spacing = 10;
        HorizontalAlignment = HorizontalAlignment.Center;
        VerticalAlignment = VerticalAlignment.Center;
        Margin = new Thickness(MatTokens.Size.Space6, MatTokens.Size.Space10);
        _title.Text = title;
        _title.Themed("MatText.SectionTitle");
        var circle = MatLayout.IconTile(icon, 72, 32, MatTone.Accent, isRound: true);
        circle.HorizontalAlignment = HorizontalAlignment.Center;
        circle.Margin = new Thickness(0, 0, 0, 6);
        Children.Add(circle);
        Children.Add(_title);
        Children.Add(new TextBlock { Text = text, MaxWidth = 460, TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center }
            .Use(TextBlock.ForegroundProperty, "Mat.TextMuted"));
        if (action is not null)
        {
            action.HorizontalAlignment = HorizontalAlignment.Center;
            action.Margin = new Thickness(0, 10, 0, 0);
            Children.Add(action);
        }
    }

    /// <summary>The heading.</summary>
    public string Title => _title.Text ?? string.Empty;
}
