using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;

namespace MatDesktop;

/// <summary>A line of text. It counts while somebody types.</summary>
public sealed class MatTextField : TextBox
{
    private bool _isShowing;

    /// <summary>An empty line.</summary>
    public MatTextField(string label, int most = 120, string? placeholder = null)
    {
        // On a Mac the letters are lower than on Windows and would stand at the top.
        (MaxLength, Watermark, VerticalContentAlignment) = (most, placeholder, VerticalAlignment.Center);
        AutomationProperties.SetName(this, label);
        TextChanging += (_, _) =>
        {
            if (!_isShowing)
            {
                Changed?.Invoke(Text ?? string.Empty);
            }
        };
    }

    /// <inheritdoc />
    protected override Type StyleKeyOverride => typeof(TextBox);

    /// <summary>Somebody has typed.</summary>
    public event Action<string>? Changed;

    /// <summary>The text as others see it. While somebody types the field is theirs.</summary>
    public void Show(string text)
    {
        if (IsFocused || Text == text)
        {
            return;
        }

        _isShowing = true;
        Text = text;
        _isShowing = false;
    }

    /// <inheritdoc />
    protected override void OnGotFocus(GotFocusEventArgs e)
    {
        base.OnGotFocus(e);
        if (e.NavigationMethod != NavigationMethod.Pointer)
        {
            SelectAll();
        }
    }
}
