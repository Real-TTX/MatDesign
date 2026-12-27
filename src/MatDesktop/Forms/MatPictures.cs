using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Media;
using Avalonia.Media.Imaging;

namespace MatDesktop;

/// <summary>Small pictures under a name, as somebody else sends them: the letters of a font, the preview of an effect. Who needs one that is not here asks for it (<see cref="Asked"/>).</summary>
public sealed class MatPictures
{
    private readonly Dictionary<string, Entry> _all = new(StringComparer.Ordinal);
    private readonly HashSet<string> _asked = new(StringComparer.Ordinal);

    /// <summary>A picture is needed. Comes once for every name.</summary>
    public event Action<string>? Asked;

    /// <summary>A picture has come.</summary>
    public event Action<string>? Came;

    /// <param name="Image">The picture.</param>
    /// <param name="Scale">So many of its points are one px.</param>
    /// <param name="IsMask">Only where it is opaque counts: it is drawn in the colour of the text.</param>
    internal sealed record Entry(Bitmap Image, double Scale, bool IsMask);

    /// <summary>Puts one in.</summary>
    /// <returns>False for something that is no picture.</returns>
    public bool Set(string name, byte[] content, double scale = 1, bool isMask = false)
    {
        try
        {
            using var stream = new MemoryStream(content);
            _all[name] = new Entry(new Bitmap(stream), scale > 0 ? scale : 1, isMask);
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or NotSupportedException or NullReferenceException)
        {
            return false;
        }

        Came?.Invoke(name);
        return true;
    }

    /// <summary>Other names from now on.</summary>
    public void Clear()
    {
        _all.Clear();
        _asked.Clear();
    }

    internal Entry? Find(string name)
    {
        if (_all.TryGetValue(name, out var found))
        {
            return found;
        }

        if (_asked.Add(name))
        {
            Asked?.Invoke(name);
        }

        return null;
    }
}

/// <summary>A picture of <see cref="MatPictures"/>, and words as long as it is not there.</summary>
public sealed class MatPicture : Control
{
    /// <summary>The colour of a mask and of the words, inherited from the text around it.</summary>
    public static readonly StyledProperty<IBrush?> ForegroundProperty = TextElement.ForegroundProperty.AddOwner<MatPicture>();

    private readonly MatPictures _pictures;
    private readonly double _height;
    private readonly double _width;
    private string? _name;
    private string _words = string.Empty;

    static MatPicture() => AffectsRender<MatPicture>(ForegroundProperty);

    /// <summary>An empty picture.</summary>
    /// <param name="pictures">Where it comes from.</param>
    /// <param name="height">It keeps this height, whatever it shows.</param>
    /// <param name="width">0 for as wide as the picture is.</param>
    public MatPicture(MatPictures pictures, double height, double width = 0) => (_pictures, _height, _width, IsHitTestVisible, ClipToBounds) = (pictures, height, width, false, true);

    /// <summary>Another picture.</summary>
    public void Show(string? name, string words = "")
    {
        if (_name == name && _words == words)
        {
            return;
        }

        (_name, _words) = (name, words);
        InvalidateMeasure();
        InvalidateVisual();
    }

    /// <inheritdoc />
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _pictures.Came += OnCame;
        InvalidateMeasure();
    }

    /// <inheritdoc />
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        _pictures.Came -= OnCame;
    }

    private void OnCame(string name)
    {
        if (name == _name)
        {
            InvalidateMeasure();
            InvalidateVisual();
        }
    }

    /// <inheritdoc />
    protected override Size MeasureOverride(Size availableSize)
    {
        var width = _width > 0 ? _width : _name is not null && _pictures.Find(_name) is { } found ? found.Image.PixelSize.Width / found.Scale : Words().Width;
        return new Size(Math.Min(width, availableSize.Width), _height);
    }

    private FormattedText Words() => new(_words, MatLanguage.Culture, FlowDirection.LeftToRight, new Typeface(TextElement.GetFontFamily(this)), TextElement.GetFontSize(this), Foreground);

    private IBrush? Foreground => GetValue(ForegroundProperty);

    /// <inheritdoc />
    public override void Render(DrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (_name is null || _pictures.Find(_name) is not { } found)
        {
            var words = Words();
            context.DrawText(words, new Point(_width > 0 ? Math.Max(0, (Bounds.Width - words.Width) / 2) : 0, (Bounds.Height - words.Height) / 2));
            return;
        }

        var size = new Size(found.Image.PixelSize.Width / found.Scale, found.Image.PixelSize.Height / found.Scale);

        // a picture with a width of its own is fitted into it, another one keeps its size and is cut at the right
        var shrink = _width > 0 ? Math.Min(1, Math.Min(Bounds.Width / size.Width, Bounds.Height / size.Height)) : 1;
        size *= shrink;
        var place = new Rect(new Point(_width > 0 ? (Bounds.Width - size.Width) / 2 : 0, (Bounds.Height - size.Height) / 2), size);
        if (!found.IsMask)
        {
            context.DrawImage(found.Image, new Rect(found.Image.Size), place);
            return;
        }

        using (context.PushOpacityMask(new ImageBrush(found.Image) { Stretch = Stretch.Fill }, place))
        {
            context.FillRectangle(Foreground ?? Brushes.Transparent, place);
        }
    }
}
