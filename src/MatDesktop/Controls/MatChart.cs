using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

namespace MatDesktop;

/// <summary>The kind of a <see cref="MatChart"/>.</summary>
public enum MatChartKind
{
    /// <summary>Bars side by side, one per series.</summary>
    Bar = 0,

    /// <summary>A line per series.</summary>
    Line = 1,

    /// <summary>The parts of a whole; one series.</summary>
    Ring = 2,
}

/// <summary>One series of a chart.</summary>
/// <param name="Name">Its name, for the legend and the heading of its column.</param>
/// <param name="Values">A value per label. A series that is shorter than the labels has no value there yet.</param>
/// <param name="Texts">The same values as the program shows them (<c>12.400,00 €</c>). The chart writes these and never formats a value itself.</param>
/// <param name="IsComparison">The series the others are measured against (the year before): it is drawn in the quiet colour.</param>
public sealed record MatChartSeries(string Name, IReadOnlyList<decimal> Values, IReadOnlyList<string> Texts, bool IsComparison = false);

/// <summary>What a <see cref="MatChart"/> shows.</summary>
/// <param name="Kind">The kind of the chart.</param>
/// <param name="Labels">The categories ("Jan", "Feb" …); of a ring its parts.</param>
/// <param name="Series">One to four series; a ring has one.</param>
public sealed record MatChartData(MatChartKind Kind, IReadOnlyList<string> Labels, IReadOnlyList<MatChartSeries> Series)
{
    /// <summary>The category that is still running (this month): it is drawn paler. Null: none.</summary>
    public int? Partial { get; init; }

    /// <summary>What the categories are ("Month"), the heading of the first column of the table.</summary>
    public string? Category { get; init; }

    /// <summary>The sum in the middle of a ring, as the program shows it. The chart adds nothing up; null: the middle is empty.</summary>
    public string? Total { get; init; }

    /// <summary>The word above the sum.</summary>
    public string? TotalLabel { get; init; }
}

/// <summary>A row of the table of a chart: a category and the texts of its values.</summary>
/// <param name="Index">Its place among the categories.</param>
/// <param name="Label">The category.</param>
/// <param name="Texts">A text per series; empty where a series has no value.</param>
/// <param name="IsPartial">The category is still running.</param>
public sealed record MatChartRow(int Index, string Label, IReadOnlyList<string> Texts, bool IsPartial);

/// <summary>
/// A chart in the content of a card: bars, lines or a ring, in the colours of the tokens (the ones of MatUi's <c>mat-chart</c>), with the same numbers as a table one click away. The pointer or the
/// arrow keys choose a category, and the line below the drawing says its values; a screen reader hears them there. More than four series, more than six parts of a ring and a ring with a negative
/// part are no drawing any more but the table alone. The chart shows what it is given: it adds nothing up and formats no value, only the marks of its axis are its own.
/// </summary>
public sealed class MatChart : Border
{
    /// <summary>More series than these are the table alone.</summary>
    public const int MostSeries = 4;

    /// <summary>More parts of a ring than these are the table alone.</summary>
    public const int MostParts = 6;

    private const int MostSpoken = 24;
    private const double BesideRing = 340; // from this width on the legend of a ring stands beside it

    private readonly MatChartPlot _plot = new();
    private readonly WrapPanel _legend = new() { Margin = new Thickness(0, 0, 0, MatTokens.Size.Space2) };
    private readonly StackPanel _parts = new() { Spacing = MatTokens.Size.Space2, VerticalAlignment = VerticalAlignment.Center };
    private readonly TextBlock _readout = new TextBlock { VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis }.Themed("MatText.Muted");
    private readonly TextBlock _empty = new TextBlock { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }.Themed("MatText.Muted");
    private readonly DockPanel _drawing;
    private readonly Panel _body = new();
    private readonly DockPanel _foot;
    private readonly string _name;
    private MatTable<MatChartRow>? _table;
    private MatChartData? _data;
    private bool _isTable;
    private bool _offersTable = true;

    /// <summary>An empty chart; <paramref name="name"/> is what a screen reader calls it ("Revenue per month").</summary>
    public MatChart(string name)
    {
        _name = name;
        _readout.TextWrapping = TextWrapping.NoWrap;
        AutomationProperties.SetLiveSetting(_readout, AutomationLiveSetting.Polite);
        _empty.Text = MatText.Get("chart.empty");
        TableButton = new Button { HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(MatTokens.Size.Space2, 0, 0, 0) }.Themed("MatButton.Icon");
        TableButton.Click += (_, _) => IsTable = !IsTable;
        _drawing = new DockPanel { Children = { _parts, _legend.Docked(Dock.Top), _plot } };
        _foot = new DockPanel { MinHeight = MatTokens.Size.ControlHSm, Margin = new Thickness(0, MatTokens.Size.Space1, 0, 0), Children = { TableButton.Docked(Dock.Right), _readout } };
        _plot.SelectedChanged += (_, _) => ShowReadout();
        SizeChanged += (_, _) => PlaceParts();
        Child = new DockPanel { Children = { _foot.Docked(Dock.Bottom), _body } };
        PlotHeight = 220;
        Refresh();
    }

    /// <summary>The height of the drawing with its legend, and of the table in its place. The line below it comes on top.</summary>
    public double PlotHeight
    {
        get => _body.Height;
        set => _body.Height = value;
    }

    /// <summary>What it shows; null: nothing yet, it is blank until the first data (a chart that is still loading is not an empty one, A11Y-10).</summary>
    public MatChartData? Data
    {
        get => _data;
        set
        {
            if (_data is null || value is null || !_data.Labels.SequenceEqual(value.Labels))
            {
                _plot.Selected = null; // fresh values of the same categories leave the chosen one
            }

            _data = value;
            Refresh();
        }
    }

    /// <summary>The numbers as a table in place of the drawing. Data that cannot be drawn is a table whatever this says.</summary>
    public bool IsTable
    {
        get => _isTable;
        set
        {
            _isTable = value;
            Refresh();
        }
    }

    /// <summary>False where the page shows the same numbers as a table of its own: then there is no <see cref="TableButton"/>.</summary>
    public bool OffersTable
    {
        get => _offersTable;
        set
        {
            _offersTable = value;
            Refresh();
        }
    }

    /// <summary>The category whose values the line below the drawing says; null: none.</summary>
    public int? Selected
    {
        get => _plot.Selected;
        set => _plot.Selected = value;
    }

    /// <summary>Between the drawing and the table.</summary>
    public Button TableButton { get; }

    /// <summary>The numbers as the table and a screen reader get them.</summary>
    public IReadOnlyList<MatChartRow> Rows => _data is null ? [] : [.. _data.Labels.Select((label, at) => new MatChartRow(at, label, [.. _data.Series.Select(series => TextAt(series, at))], _data.Partial == at))];

    /// <summary>The table while it is shown.</summary>
    public MatTable<MatChartRow>? Table => _table;

    /// <summary>The line below the drawing: the values of <see cref="Selected"/>.</summary>
    public string Readout => _readout.Text ?? string.Empty;

    /// <summary>True when there are values and they can be drawn.</summary>
    public bool CanDraw => _data is { } data && HasValues(data) && (data.Kind == MatChartKind.Ring
        ? data.Series.Count == 1 && data.Labels.Count <= MostParts && data.Series[0].Values.Count >= data.Labels.Count && data.Series[0].Values.Take(data.Labels.Count).All(value => value >= 0) && data.Series[0].Values.Take(data.Labels.Count).Any(value => value > 0)
        : data.Series.Count <= MostSeries);

    /// <summary>The drawing (tests).</summary>
    internal MatChartPlot Plot => _plot;

    /// <summary>The names in the legend, as they are shown (tests).</summary>
    internal IReadOnlyList<string> LegendTexts => [.. (_legend.IsVisible ? _legend.Children : _parts.IsVisible ? _parts.Children : []).OfType<Panel>().Select(entry => string.Join(" ", entry.Children.OfType<TextBlock>().Select(text => text.Text)))];

    internal static decimal? ValueAt(MatChartSeries series, int at) => at < series.Values.Count ? series.Values[at] : null;

    private static string TextAt(MatChartSeries series, int at) => at < series.Texts.Count ? series.Texts[at] : string.Empty;

    private static bool HasValues(MatChartData data) => data.Labels.Count > 0 && data.Series.Any(series => series.Values.Count > 0);

    private void Refresh()
    {
        var focus = _body.FocusWithin();
        var hasValues = _data is not null && HasValues(_data);
        _foot.IsVisible = hasValues;
        _plot.Data = CanDraw ? _data : null;
        var isTable = hasValues && (_isTable || !CanDraw);
        var isDrawn = _body.Children.Contains(_drawing);
        if (!hasValues || isTable || !isDrawn) // a drawing that stays keeps the keyboard
        {
            _body.Children.Clear();
        }

        _table = null;
        if (_data is null)
        {
            return;
        }

        if (!hasValues)
        {
            _body.Children.Add(_empty);
            return;
        }

        TableButton.IsVisible = CanDraw && _offersTable;
        TableButton.Content = new MatIcon { Icon = isTable ? "bar-chart" : "table", Size = 16 };
        var word = MatText.Get(isTable ? "chart.chart" : "chart.table");
        AutomationProperties.SetName(TableButton, word);
        ToolTip.SetTip(TableButton, word);
        if (isTable)
        {
            _body.Children.Add(_table = NewTable(_data));
            if (focus is { } method)
            {
                _table.FocusChosen(method);
            }
        }
        else
        {
            ShowLegend(_data);
            PlaceParts();
            if (!isDrawn)
            {
                _body.Children.Add(_drawing);
                if (focus is { } method)
                {
                    _plot.Focus(method);
                }
            }

            AutomationProperties.SetName(_plot, _name);
            AutomationProperties.SetHelpText(_plot, Spoken());
        }

        ShowReadout();
    }

    /// <summary>What a screen reader reads out of the drawing: every value while it is a table somebody can listen to, and how to go through them.</summary>
    private string Spoken() => string.Join(". ", [.. (_data!.Labels.Count <= MostSpoken ? Enumerable.Range(0, _data.Labels.Count).Select(WordsOf) : []), MatText.Get("chart.keys")]);

    private string WordsOf(int at)
    {
        var data = _data!;
        var values = data.Series.Where(series => TextAt(series, at).Length > 0).Select(series => data.Series.Count == 1 ? TextAt(series, at) : $"{series.Name} {TextAt(series, at)}");
        return $"{data.Labels[at]}{(data.Partial == at ? $" ({MatText.Get("chart.partial")})" : string.Empty)}: {string.Join(" · ", values)}";
    }

    private MatTable<MatChartRow> NewTable(MatChartData data)
    {
        var table = new MatTable<MatChartRow>(_name).AddColumn(data.Category ?? MatText.Get("chart.category"), "*", row => MatTable.TextCell(row.IsPartial ? $"{row.Label} ({MatText.Get("chart.partial")})" : row.Label, isStrong: row.IsPartial));
        for (var at = 0; at < data.Series.Count; at++)
        {
            var series = at;
            table.AddColumn(data.Series[at].Name, "*", row => MatTable.NumberCell(row.Texts[series]), alignRight: true);
        }

        table.SetItems(Rows, row => row.Index, selectFirst: false);
        return table;
    }

    private void ShowLegend(MatChartData data)
    {
        _legend.Children.Clear();
        _parts.Children.Clear();
        var isRing = data.Kind == MatChartKind.Ring;
        if (isRing)
        {
            for (var at = 0; at < data.Labels.Count; at++)
            {
                _parts.Children.Add(Entry(new MatChartKey(at) { IsPartial = data.Partial == at }, data.Labels[at], TextAt(data.Series[0], at)));
            }
        }
        else
        {
            if (data.Series.Count > 1 || (data.Partial is not null && data.Series[0].Name.Length > 0)) // "in progress" alone would say nothing about the other bars
            {
                var inks = MatChartPlot.InksOf(data);
                for (var at = 0; at < data.Series.Count; at++)
                {
                    _legend.Children.Add(Entry(new MatChartKey(inks[at]), data.Series[at].Name, null));
                }
            }

            if (data.Partial is not null)
            {
                _legend.Children.Add(Entry(new MatChartKey(0) { IsPartial = true }, MatText.Get("chart.partial"), null));
            }
        }

        _legend.IsVisible = _legend.Children.Count > 0;
        _parts.IsVisible = isRing;
    }

    /// <summary>One line of the legend. The name gives way when there is no room, the value never does.</summary>
    private static Grid Entry(MatChartKey key, string name, string? value)
    {
        var words = new TextBlock { Text = name, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(MatTokens.Size.Space2, 0, MatTokens.Size.Space4, 0), TextTrimming = TextTrimming.CharacterEllipsis, MaxWidth = 220 }.Themed("MatText.Muted");
        words.TextWrapping = TextWrapping.NoWrap;
        ToolTip.SetTip(words, name);
        var entry = new Grid { ColumnDefinitions = new ColumnDefinitions(value is null ? "Auto,Auto" : "Auto,*,Auto"), Children = { key.Cell(0, 0), words.Cell(0, 1) } };
        if (value is not null)
        {
            var number = MatTable.NumberCell(value, isStrong: true);
            entry.Children.Add(number.Cell(0, 2));
        }

        return entry;
    }

    /// <summary>The parts of a ring stand beside it, or below it where that is too narrow.</summary>
    private void PlaceParts()
    {
        var isBeside = Bounds.Width is 0 or >= BesideRing;
        DockPanel.SetDock(_parts, isBeside ? Dock.Right : Dock.Bottom);
        _parts.Width = isBeside && Bounds.Width > 0 ? Math.Min(300, Bounds.Width * 0.5) : double.NaN;
        _parts.Margin = isBeside ? new Thickness(MatTokens.Size.Space4, 0, 0, 0) : new Thickness(0, MatTokens.Size.Space2, 0, 0);
    }

    private void ShowReadout()
    {
        if (_data is not { } data || Selected is not { } at || at >= data.Labels.Count || _table is not null)
        {
            _readout.Text = string.Empty;
            return;
        }

        _readout.Text = WordsOf(at);
        ToolTip.SetTip(_readout, _readout.Text);
    }
}
