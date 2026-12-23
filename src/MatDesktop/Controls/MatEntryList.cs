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
    private readonly Action _handPagerFocusOnLater;
    private object? _wantedKey; // the entry the next refresh chooses when it is there
    private int _pageIndex;
    private bool _isRefreshing;
    private bool _isLoaded;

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
        Toolbar.Changed += (_, _) =>
        {
            // a filter the page restores, or a search while the first load runs: the first Refresh applies it, and until then the list does not say that it is empty (A11Y-10)
            if (_isLoaded)
            {
                GoTo(0);
            }
        };
        Pager.PageChanged += (_, index) =>
        {
            GoTo(index);
            _wantedKey = ChosenKey; // who turns the page chooses there: an entry that left the list and comes back later does not turn it back
        };
        Table.SelectionChanged += (_, _) =>
        {
            // what the person or the page chose; what a refresh chose, Refresh decides
            if (!_isRefreshing)
            {
                _wantedKey = ChosenKey;
            }
        };

        // a click on the row that is chosen already chooses it too, although the selection does not change
        Table.List.AddHandler(InputElement.TappedEvent, (_, _) => _wantedKey = ChosenKey, RoutingStrategies.Bubble, handledEventsToo: true);
        _handPagerFocusOnLater = Pager.HandFocusOnLater(method =>
        {
            if (!Pager.IsVisible)
            {
                Table.FocusChosen(method);
            }
        });
    }

    /// <summary>
    /// The key of the entry whose row is chosen on screen, or null when none is; also inside a handler of <see cref="MatTable{T}.SelectionChanged"/>. Edit and Delete act on this one.
    /// Setting it changes nothing yet: the next <see cref="Refresh"/> chooses that entry (one the page just made, a record that was renamed) and shows its page.
    /// </summary>
    public object? ChosenKey
    {
        get => Table.SelectedItem is { } entry ? _keyOf(entry) : null;
        set => _wantedKey = value;
    }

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

    /// <summary>
    /// Loads the entries and shows the page again; the chosen entry stays chosen, also when it stands on another page now (a new entry came above it, or the page set <see cref="ChosenKey"/> to
    /// an entry that was just made): then that page is shown. A chosen entry that is gone gives way to another row; when it comes back before the person chose one, it is chosen again.
    /// </summary>
    public void Refresh()
    {
        _isLoaded = true;
        Load(followsChosen: true);
    }

    private void Load(bool followsChosen)
    {
        var search = Toolbar.SearchText;
        var all = _load();
        var entries = search.Length == 0 ? all : all.Where(entry => _matches(entry, search));
        Matching = [.. Arrange is null ? entries : Arrange(entries)];
        var pageCount = Math.Max(1, (Matching.Count + _pageSize - 1) / _pageSize);
        if (followsChosen)
        {
            // to the page of the wanted entry; when it is not there, to the one of the entry chosen on screen
            List<object?> keys = [.. Matching.Select(_keyOf)];
            var at = _wantedKey is null ? -1 : keys.IndexOf(_wantedKey);
            at = at < 0 && ChosenKey is { } chosen ? keys.IndexOf(chosen) : at;
            _pageIndex = at < 0 ? _pageIndex : at / _pageSize;
        }

        _pageIndex = Math.Clamp(_pageIndex, 0, pageCount - 1);
        _isRefreshing = true;
        try
        {
            Table.SetItems([.. Matching.Skip(_pageIndex * _pageSize).Take(_pageSize)], _keyOf, preferredKey: _wantedKey);
        }
        finally
        {
            _isRefreshing = false;
        }

        // the next refresh looks for the row chosen now, unless the wanted entry left the list itself (not only the rows shown: a search, a filter, another page): it may come back
        if (_wantedKey is null || all.Any(entry => Equals(_keyOf(entry), _wantedKey)))
        {
            _wantedKey = ChosenKey;
        }

        // with a single page the pager has no buttons: the focus that one of them had goes to the chosen row (A11Y-09)
        var pagerFocus = Pager.FocusWithin();
        Pager.Show(_pageIndex, pageCount, Matching.Count, _pageSize);
        if (pagerFocus is null)
        {
            _handPagerFocusOnLater();
        }
        else if (pageCount == 1)
        {
            Table.FocusChosen(pagerFocus.Value);
        }
    }

    private void GoTo(int pageIndex)
    {
        _pageIndex = pageIndex;
        Load(followsChosen: false);
    }
}
