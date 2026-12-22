using Avalonia.Input;
using Avalonia.Interactivity;

namespace MatDesktop;

/// <summary>
/// A list that lies in memory, in one piece: the toolbar, the table and the pager, joined (DESK-12). The program says where the entries come from, which ones match a search and how they are
/// arranged; the toolbar and the pager call <see cref="Refresh"/>, and so does the program when its data changed. For a list that a server pages, take <see cref="MatListToolbar"/>,
/// <see cref="MatTable{T}"/> and <see cref="MatPager"/> on their own.
/// </summary>
public sealed class MatEntryList<T>
    where T : class
{
    private readonly Func<IReadOnlyList<T>> _load;
    private readonly Func<T, string, bool> _matches;
    private readonly Func<T, object> _keyOf;
    private readonly int _pageSize;
    private int _pageIndex;
    private bool _isRefreshing;

    /// <summary>
    /// A list: the prompt of its search ("Search invoices", null for "Search"), its name for a screen reader, its entries, which of them a search finds, the key of an entry (the chosen one is
    /// found again by it), and the entries of one page.
    /// </summary>
    public MatEntryList(string? searchPrompt, string name, Func<IReadOnlyList<T>> load, Func<T, string, bool> matches, Func<T, object> keyOf, int pageSize = 50)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(pageSize, 1);
        _load = load;
        _matches = matches;
        _keyOf = keyOf;
        _pageSize = pageSize;
        Toolbar = new MatListToolbar(searchPrompt);
        Table = new MatTable<T>(name);
        Pager = new MatPager(hideWhenSingle: true);
        Toolbar.Changed += (_, _) => GoTo(0);
        Pager.PageChanged += (_, index) =>
        {
            GoTo(index);
            ChosenKey = SelectedKey; // who turns the page chooses there: an entry that left the list and comes back later does not turn it back
        };
        Table.SelectionChanged += (_, _) =>
        {
            // what the person or the page chose; what a refresh chose, Refresh decides
            if (!_isRefreshing)
            {
                ChosenKey = SelectedKey;
            }
        };

        // a click on the row that is chosen already chooses it too, although the selection does not change
        Table.List.AddHandler(InputElement.TappedEvent, (_, _) => ChosenKey = SelectedKey, RoutingStrategies.Bubble, handledEventsToo: true);
    }

    /// <summary>
    /// The key of the chosen entry: the row chosen on screen, by the person or by a refresh (a search that hides the chosen row chooses another, and that one stays chosen when the search goes).
    /// An entry that left the list itself stays the chosen one until the page gives another key (a record that was renamed) or it is back: a refresh chooses it whenever it is there.
    /// </summary>
    public object? ChosenKey { get; set; }

    /// <summary>The toolbar: goes to <see cref="MatPage.SetToolbar"/>.</summary>
    public MatListToolbar Toolbar { get; }

    /// <summary>The table: the <see cref="MatPage.Body"/> of the page.</summary>
    public MatTable<T> Table { get; }

    /// <summary>The pager: goes beside the actions, <see cref="MatPage.SetFooter"/>. It is hidden while everything stands on one page.</summary>
    public MatPager Pager { get; }

    /// <summary>The filters and the order of the toolbar's choices, applied after the search.</summary>
    public Func<IEnumerable<T>, IEnumerable<T>>? Arrange { get; set; }

    /// <summary>The entries of all pages after the search and the filters.</summary>
    public IReadOnlyList<T> Matching { get; private set; } = [];

    private object? SelectedKey => Table.SelectedItem is { } entry ? _keyOf(entry) : null;

    /// <summary>
    /// Loads the entries and shows the page again; the chosen entry stays chosen, also when it stands on another page now (a new entry came above it, or the page set <see cref="ChosenKey"/> to
    /// an entry that was just made): then that page is shown.
    /// </summary>
    public void Refresh() => Load(followsChosen: true);

    private void Load(bool followsChosen)
    {
        var search = Toolbar.SearchText;
        var all = _load();
        var entries = search.Length == 0 ? all : all.Where(entry => _matches(entry, search));
        Matching = [.. Arrange is null ? entries : Arrange(entries)];
        var pageCount = Math.Max(1, (Matching.Count + _pageSize - 1) / _pageSize);
        if (followsChosen && ChosenKey is not null)
        {
            var at = Matching.Select(_keyOf).TakeWhile(key => !Equals(key, ChosenKey)).Count();
            _pageIndex = at < Matching.Count ? at / _pageSize : _pageIndex;
        }

        _pageIndex = Math.Clamp(_pageIndex, 0, pageCount - 1);
        _isRefreshing = true;
        try
        {
            Table.SetItems([.. Matching.Skip(_pageIndex * _pageSize).Take(_pageSize)], _keyOf, preferredKey: ChosenKey);
        }
        finally
        {
            _isRefreshing = false;
        }

        // the row chosen now is the chosen entry, unless the chosen one left the list itself (not only the rows shown: a search, a filter, another page)
        if (ChosenKey is null || all.Any(entry => Equals(_keyOf(entry), ChosenKey)))
        {
            ChosenKey = SelectedKey;
        }

        // with a single page the pager has no buttons: the focus that one of them had goes to the chosen row (A11Y-09)
        var pagerFocus = Pager.FocusWithin();
        Pager.Show(_pageIndex, pageCount, Matching.Count, _pageSize);
        if (pagerFocus is { } method && pageCount == 1)
        {
            Table.FocusChosen(method);
        }
    }

    private void GoTo(int pageIndex)
    {
        _pageIndex = pageIndex;
        Load(followsChosen: false);
    }
}
