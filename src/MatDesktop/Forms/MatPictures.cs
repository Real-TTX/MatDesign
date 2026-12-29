using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Media;
using Avalonia.Media.Imaging;

namespace MatDesktop;

/// <summary>
/// Small pictures under a name, as somebody else sends them: the letters of a font, the preview of an effect. Who needs one that is not here asks for it (<see cref="Asked"/>). When they are more than
/// <see cref="Most"/> those that nobody has drawn for the longest time go, and are asked for again.
/// </summary>
public sealed class MatPictures
{
    private readonly Dictionary<string, Entry> _all = new(StringComparer.Ordinal);
    private readonly HashSet<string> _asked = new(StringComparer.Ordinal);
    private long _bytes;
    private long _uses;

    /// <summary>So many bytes in memory.</summary>
    public long Most { get; init; } = 96L * 1024 * 1024;

    /// <summary>A picture is needed. Comes once for every name.</summary>
    public event Action<string>? Asked;

    /// <summary>A picture has come.</summary>
    public event Action<string>? Came;

    /// <param name="Image">The picture.</param>
    /// <param name="Scale">So many of its points are one px.</param>
    /// <param name="IsMask">Only where it is opaque counts: it is drawn in the colour of the text.</param>
    internal sealed record Entry(Bitmap Image, double Scale, bool IsMask)
    {
        public long LastUse { get; set; }

        public long Bytes => 4L * Image.PixelSize.Width * Image.PixelSize.Height;

        public Size Size => new(Image.PixelSize.Width / Scale, Image.PixelSize.Height / Scale);
    }

    /// <summary>Puts one in.</summary>
    /// <returns>False for something that is no picture.</returns>
    public bool Set(string name, byte[] content, double scale = 1, bool isMask = false)
    {
        try
        {
            using var stream = new MemoryStream(content);
            var entry = new Entry(new Bitmap(stream), scale > 0 ? scale : 1, isMask) { LastUse = ++_uses };
            Forget(name);
            _all[name] = entry;
            _bytes += entry.Bytes;
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or NotSupportedException or NullReferenceException)
        {
            return false;
        }

        while (_bytes > Most && _all.Count > 1)
        {
            Forget(_all.MinBy(pair => pair.Value.LastUse).Key);
        }

        Came?.Invoke(name);
        return true;
    }

    /// <summary>Not disposed: it may be on its way to the screen.</summary>
    private void Forget(string name)
    {
        if (_all.Remove(name, out var old))
        {
            _bytes -= old.Bytes;
            _asked.Remove(name);
        }
    }

    /// <summary>Draws one as large as it is, or as it fits into the room.</summary>
    /// <param name="context">Where to.</param>
    /// <param name="name">Which one.</param>
    /// <param name="room">It stands in the middle of it.</param>
    /// <param name="ink">The colour of a mask.</param>
    /// <param name="isAtLeft">At the left of the room instead, and cut at its right.</param>
    /// <param name="grows">A small one is drawn larger, up to the room.</param>
    /// <returns>False as long as it is not there.</returns>
    public bool Draw(DrawingContext context, string name, Rect room, IBrush? ink, bool isAtLeft = false, bool grows = false)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (Find(name) is not { } found)
        {
            return false;
        }

        var size = found.Size;
        var by = isAtLeft ? Math.Min(1, room.Width / size.Width) : Math.Min(room.Width / size.Width, room.Height / size.Height);
        size *= grows ? by : Math.Min(1, by);
        Draw(context, found, new Rect(new Point(isAtLeft ? room.X : room.X + (room.Width - size.Width) / 2, room.Y + (room.Height - size.Height) / 2), size), ink);
        return true;
    }

    private static void Draw(DrawingContext context, Entry found, Rect place, IBrush? ink)
    {
        if (!found.IsMask)
        {
            using (context.PushRenderOptions(new RenderOptions { BitmapInterpolationMode = BitmapInterpolationMode.HighQuality }))
            {
                context.DrawImage(found.Image, new Rect(found.Image.Size), place);
            }

            return;
        }

        using (context.PushOpacityMask(new ImageBrush(found.Image) { Stretch = Stretch.Fill }, place))
        {
            context.FillRectangle(ink ?? Brushes.Transparent, place);
        }
    }

    /// <summary>Other names from now on.</summary>
    public void Clear()
    {
        _all.Clear();
        _asked.Clear();
        _bytes = 0;
    }

    internal Entry? Find(string name)
    {
        if (_all.TryGetValue(name, out var found))
        {
            found.LastUse = ++_uses;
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
        var width = _width > 0 ? _width : _name is not null && _pictures.Find(_name) is { } found ? found.Size.Width : Words().Width;
        return new Size(Math.Min(width, availableSize.Width), _height);
    }

    private FormattedText Words() => new(_words, MatLanguage.Culture, FlowDirection.LeftToRight, new Typeface(TextElement.GetFontFamily(this)), TextElement.GetFontSize(this), Foreground);

    private IBrush? Foreground => GetValue(ForegroundProperty);

    /// <inheritdoc />
    public override void Render(DrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (_name is null || _pictures.Find(_name) is null)
        {
            var words = Words();
            context.DrawText(words, new Point(_width > 0 ? Math.Max(0, (Bounds.Width - words.Width) / 2) : 0, (Bounds.Height - words.Height) / 2));
            return;
        }

        // a picture with a width of its own is fitted into it, another one keeps its size and is cut at the right
        _pictures.Draw(context, _name, new Rect(Bounds.Size), Foreground, isAtLeft: _width <= 0);
    }
}
