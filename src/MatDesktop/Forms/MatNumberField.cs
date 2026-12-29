using System.Globalization;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;

namespace MatDesktop;

/// <summary>A number. It counts while somebody types; Enter, Escape or a click elsewhere ends that, the arrows go up and down by a step (with Shift by ten).</summary>
public sealed class MatNumberField : TextBox
{
    private readonly MatField _field;
    private readonly bool _isInDialog;
    private double _value;
    private bool _isChanged;
    private bool _isShowing;
    private bool _isMixed;

    /// <summary>A number of a bar or a form.</summary>
    /// <param name="field">Its limits and its name.</param>
    /// <param name="isInDialog">As large as the other fields of a dialog, whose buttons take Enter and Escape.</param>
    public MatNumberField(MatField field, bool isInDialog = false)
    {
        ArgumentNullException.ThrowIfNull(field);
        (_field, _isInDialog, MaxLength, VerticalContentAlignment) = (field, isInDialog, 9, VerticalAlignment.Center);
        if (!isInDialog)
        {
            (MinHeight, Height, Width, Padding, VerticalAlignment) = (0, 28, 54, new Thickness(8, 0), VerticalAlignment.Center);
            this.Use(FontSizeProperty, "Mat.FontSizeSm");
        }

        AutomationProperties.SetName(this, field.Title ?? field.Label);
        TextChanging += (_, _) => Read();
    }

    /// <inheritdoc />
    protected override Type StyleKeyOverride => typeof(TextBox);

    /// <summary>A new value; true while somebody is still typing.</summary>
    public event Action<double, bool>? Changed;

    /// <summary>Somebody begins to type or is done with it.</summary>
    public event Action? Typing;

    /// <summary>The value as others see it. While somebody types the field is theirs.</summary>
    /// <param name="value">The number.</param>
    /// <param name="isMixed">It stands for several that are not alike: "31+".</param>
    public void Show(double value, bool isMixed = false)
    {
        (_value, _isMixed) = (value, isMixed);
        if (!IsFocused)
        {
            Write(value);
        }
    }

    /// <summary>With a comma or a point, whatever the language is.</summary>
    public static double? Parse(string? text) =>
        double.TryParse(text?.Trim().TrimEnd('+').Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var value) && double.IsFinite(value) ? value : null;

    /// <summary>The decimal point of the program (<see cref="MatLanguage.Culture"/>), without groups of thousands.</summary>
    internal static string Write(double value, int digits) => Math.Round(value, digits, MidpointRounding.AwayFromZero).ToString("0." + new string('#', digits), MatLanguage.Culture);

    private void Write(double value)
    {
        _isShowing = true;
        Text = Write(value, Math.Max(_field.Digits, _field.Digits == 0 && _field.Step >= 1 ? 0 : 2)) + (_isMixed ? "+" : string.Empty);
        _isShowing = false;
    }

    private void Read()
    {
        if (_isShowing || !IsFocused || Parse(Text) is not { } value)
        {
            return;
        }

        _value = Math.Clamp(value, _field.Min, _field.Max);
        (_isChanged, _isMixed) = (true, false);
        Changed?.Invoke(_value, true);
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

        if (e.NavigationMethod != NavigationMethod.Pointer)
        {
            SelectAll();
        }
    }

    /// <inheritdoc />
    protected override void OnLostFocus(RoutedEventArgs e)
    {
        base.OnLostFocus(e);
        Write(_value);
        if (_isChanged)
        {
            _isChanged = false;
            Changed?.Invoke(_value, false);
        }

        Typing?.Invoke();
    }

    /// <inheritdoc />
    protected override void OnKeyDown(KeyEventArgs e)
    {
        ArgumentNullException.ThrowIfNull(e);
        switch (e.Key)
        {
            case Key.Enter or Key.Escape when !_isInDialog:
                TopLevel.GetTopLevel(this)?.FocusManager?.ClearFocus();
                break;
            case Key.Up or Key.Down:
                var by = _field.Step * (e.KeyModifiers.HasFlag(KeyModifiers.Shift) ? 10 : 1);
                var value = Math.Clamp(Math.Round(_value + (e.Key == Key.Up ? by : -by), 6), _field.Min, _field.Max);
                _isMixed = false;
                Write(value);
                CaretIndex = Text?.Length ?? 0;
                if (value == _value)
                {
                    break;
                }

                (_value, _isChanged) = (value, true);
                Changed?.Invoke(value, true);
                break;
            default:
                base.OnKeyDown(e);
                return;
        }

        e.Handled = true;
    }
}
