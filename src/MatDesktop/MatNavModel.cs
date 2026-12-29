// Plain C#, only System: the menu of a program as data, which any front end can draw (MatNav in Avalonia).
namespace MatDesktop;

/// <summary>
/// The tone of a count, a pill, a message or a tile: which colour of the toolkit it takes (<c>MatTones</c> has the resource keys). A tone never stands alone (COLOR-04): a word, a number or an
/// icon goes with it.
/// </summary>
public enum MatTone
{
    /// <summary>Quiet: grey. The tone of what needs no attention (a draft, a count that only informs).</summary>
    Muted,

    /// <summary>The accent of the program.</summary>
    Accent,

    /// <summary>Under way (sent, running): blue.</summary>
    Info,

    /// <summary>Good (paid, up to date): green.</summary>
    Success,

    /// <summary>Needs attention soon: amber.</summary>
    Warning,

    /// <summary>Wrong or late (overdue, failed): red.</summary>
    Danger,
}

/// <summary>
/// An entry of a menu: its key (what the program is told when it is chosen, <c>invoices</c>), the icon of the sprite, its label, the shortcut named in its tooltip (<c>Ctrl+2</c>), a count and
/// the tone of the count (<see cref="MatTone.Warning"/> and <see cref="MatTone.Danger"/> are tinted, every other is grey; null or 0 shows none). <paramref name="IsPrimaryAction"/> fills the entry
/// with the accent (SHELL-19): the one thing the program is mostly used for, the first entry of the menu, without a count.
/// </summary>
public sealed record MatNavEntry(string Key, string Icon, string Label, string? Shortcut = null, int? Badge = null, MatTone BadgeTone = MatTone.Muted, bool IsPrimaryAction = false)
{
    /// <summary>
    /// The count in the words of the program (<c>3 overdue</c>): a screen reader hears it after the label ("Invoices, 3 overdue"), and the tooltip of the folded menu shows it. Without it they say
    /// the number alone ("Invoices, 3").
    /// </summary>
    public string? BadgeName { get; init; }
}

/// <summary>A group of a menu: its title in sentence case and its entries. Without a title they are the entries above the first group (Today, Tasks). A group without entries is not drawn.</summary>
public sealed record MatNavSection(string? Title, IReadOnlyList<MatNavEntry> Items);

/// <summary>
/// The menu of a program as data (DESK-04, DESK-13): the groups with their entries, and below the line <see cref="Bottom"/> (Connections, Settings). <c>MatNav.Model</c> draws it; a program
/// whose menu changes (a module switched on, another language of the data) makes a new model and sets it again.
/// </summary>
public sealed record MatNavModel(IReadOnlyList<MatNavSection> Sections)
{
    /// <summary>The entries under the line at the foot of the menu, in their order: connections, and Settings as the last (DESK-04).</summary>
    public IReadOnlyList<MatNavEntry> Bottom { get; init; } = [];

    /// <summary>Every entry in the order of the menu, the ones of <see cref="Bottom"/> last.</summary>
    public IEnumerable<MatNavEntry> Entries => Sections.SelectMany(s => s.Items).Concat(Bottom);

    /// <summary>The entry of a key, or null.</summary>
    public MatNavEntry? Find(string? key) => key is null ? null : Entries.FirstOrDefault(e => string.Equals(e.Key, key, StringComparison.Ordinal));

    /// <summary>What is wrong with the model, in English for the developer (a test of the program holds it empty): a key that is there twice, an entry without a key, a label or an icon, a main action that is not alone, not first or has a count.</summary>
    public IReadOnlyList<string> Problems()
    {
        var problems = new List<string>();
        var keys = new HashSet<string>(StringComparer.Ordinal);
        foreach (var entry in Entries)
        {
            if (string.IsNullOrWhiteSpace(entry.Key))
            {
                problems.Add($"The entry \"{entry.Label}\" has no key.");
            }
            else if (!keys.Add(entry.Key))
            {
                problems.Add($"The key {entry.Key} is there twice.");
            }

            if (string.IsNullOrWhiteSpace(entry.Label))
            {
                problems.Add($"The entry {entry.Key} has no label.");
            }

            if (string.IsNullOrWhiteSpace(entry.Icon))
            {
                problems.Add($"The entry {entry.Key} has no icon.");
            }
        }

        var actions = Entries.Where(e => e.IsPrimaryAction).ToList();
        if (actions.Count > 1)
        {
            problems.Add($"There is one main action in a menu, not {actions.Count}: {string.Join(", ", actions.Select(e => e.Key))}.");
        }

        problems.AddRange(actions.Where(e => e.Badge is not null).Select(e => $"The main action {e.Key} has a count."));
        if (actions.Count > 0 && !ReferenceEquals(actions[0], Entries.First()))
        {
            problems.Add($"The main action {actions[0].Key} is not the first entry.");
        }

        return problems;
    }
}
