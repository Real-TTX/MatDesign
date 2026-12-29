using Avalonia.Controls;

namespace MatDesktop;

/// <summary>A menu whose entries are made each time it opens. (Entries put into the list of a <see cref="MenuFlyout"/> while it opens do not show.)</summary>
public sealed class MatFreshMenu(Func<IEnumerable<Control>> make) : MenuFlyout
{
    private MenuFlyoutPresenter? _presenter;

    /// <summary>What it shows now.</summary>
    public IReadOnlyList<Control> Entries { get; private set; } = [];

    /// <inheritdoc />
    protected override Control CreatePresenter() => _presenter = new MenuFlyoutPresenter();

    /// <inheritdoc />
    protected override void OnOpening(System.ComponentModel.CancelEventArgs args)
    {
        _presenter!.ItemsSource = Entries = [.. make()];
        base.OnOpening(args);
    }
}
