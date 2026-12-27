using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;

namespace MatDesktop;

/// <summary>A colour as a small field; a click opens <see cref="MatColorPane"/>.</summary>
public sealed class MatColorButton : Button
{
    private readonly MatColorChip _chip = new();
    private readonly MatColorPane _pane;

    /// <summary>The button of a field of the kind "colour".</summary>
    public MatColorButton(MatField field)
    {
        ArgumentNullException.ThrowIfNull(field);
        _pane = new MatColorPane(field);
        (Width, Height, MinHeight, MinWidth, Padding, CornerRadius, Focusable) = (44, 26, 0, 0, new Thickness(2), new CornerRadius(8), false);
        (HorizontalContentAlignment, VerticalContentAlignment, Content) = (HorizontalAlignment.Stretch, VerticalAlignment.Stretch, _chip);
        this.Use(BorderBrushProperty, "Mat.BorderStrong");
        AutomationProperties.SetName(this, field.Title ?? field.Label);
        ToolTip.SetTip(this, field.Title ?? field.Label);
        var flyout = new Flyout { Content = _pane, Placement = PlacementMode.BottomEdgeAlignedRight };
        flyout.Opened += (_, _) => Watch(isOpen: true);
        flyout.Closed += (_, _) => Watch(isOpen: false);
        Flyout = flyout;
        _pane.Changed += (value, isMoving) =>
        {
            _chip.Show(value);
            Changed?.Invoke(value, isMoving);
        };
        _pane.Taking += () => Taking?.Invoke();
    }

    /// <inheritdoc />
    protected override Type StyleKeyOverride => typeof(Button);

    /// <summary>The pane is open: the keys belong to it.</summary>
    public bool IsOpen { get; private set; }

    /// <summary>Somebody holds something in the pane.</summary>
    public bool IsHeld => _pane.IsHeld;

    /// <summary>What <see cref="MatColorPane.Value"/> is; true while it still moves.</summary>
    public event Action<object?, bool>? Changed;

    /// <summary>The pane has opened or closed.</summary>
    public event Action? OpenChanged;

    /// <summary>Somebody wants to take a colour from the screen.</summary>
    public event Action? Taking;

    /// <summary>The value as others see it.</summary>
    public void Show(object? value)
    {
        if (_pane.IsHeld)
        {
            return;
        }

        _pane.Show(value);
        _chip.Show(value);
    }

    private void Watch(bool isOpen)
    {
        MatChoiceBox.Watch(isOpen);
        IsOpen = isOpen;
        OpenChanged?.Invoke();
    }
}
