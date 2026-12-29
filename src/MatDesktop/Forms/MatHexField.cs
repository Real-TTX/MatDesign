using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;

namespace MatDesktop;

/// <summary>A colour in digits. Six of them count at once; Enter or a click elsewhere also takes three.</summary>
public sealed class MatHexField : TextBox
{
    private string _color = string.Empty;
    private bool _isShowing;

    /// <summary>An empty field.</summary>
    public MatHexField()
    {
        (MinHeight, Height, Padding, VerticalContentAlignment, MaxLength) = (0, 28, new Thickness(8, 0), VerticalAlignment.Center, 7);
        this.Use(FontSizeProperty, "Mat.FontSizeSm");
        AutomationProperties.SetName(this, MatText.Get("form.hex"));
        TextChanging += (_, _) => Read(isDone: false);
    }

    /// <inheritdoc />
    protected override Type StyleKeyOverride => typeof(TextBox);

    /// <summary>A whole colour stands there.</summary>
    public event Action<string>? Changed;

    /// <summary>Somebody begins to type or is done with it.</summary>
    public event Action? Typing;

    /// <summary>The colour as others see it; empty for none. While somebody types the field is theirs.</summary>
    public void Show(string color)
    {
        _color = color;
        if (!IsFocused)
        {
            Write();
        }
    }

    private void Write()
    {
        _isShowing = true;
        Text = _color.ToUpperInvariant();
        _isShowing = false;
    }

    private void Read(bool isDone)
    {
        if (_isShowing || (!isDone && (!IsFocused || Text?.TrimStart('#').Length != 6)) || MatHsv.Hex(Text) is not { } color || color == _color)
        {
            return;
        }

        _color = color;
        Changed?.Invoke(color);
    }

    /// <inheritdoc />
    protected override void OnGotFocus(GotFocusEventArgs e)
    {
        base.OnGotFocus(e);
        if (e.NavigationMethod == NavigationMethod.Unspecified && MatChoiceBox.IsListOpen)
        {
            TopLevel.GetTopLevel(this)?.FocusManager?.ClearFocus();
        }
        else
        {
            Typing?.Invoke();
        }
    }

    /// <inheritdoc />
    protected override void OnLostFocus(RoutedEventArgs e)
    {
        base.OnLostFocus(e);
        Read(isDone: true);
        Write();
        Typing?.Invoke();
    }

    /// <inheritdoc />
    protected override void OnKeyDown(KeyEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        if (e.Key is not (Key.Enter or Key.Escape))
        {
            base.OnKeyDown(e);
            return;
        }

        e.Handled = true;
        TopLevel.GetTopLevel(this)?.FocusManager?.ClearFocus();
    }
}
