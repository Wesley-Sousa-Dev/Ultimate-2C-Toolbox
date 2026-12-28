using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace Ultimate2CBattery;

/// <summary>Decodes the images of a theme and applies blur and vividness. Keeps the latest results, so moving a slider stays smooth.</summary>
public static class LayerImages
{
    const int MaxSide = 1600, MaxPixels = 100_000_000;
    static readonly Dictionary<(byte[] Data, int Blur, int Vivid), BitmapSource?> cache = [];

    public static BitmapSource? Get(byte[] data, double blur, double vividness)
    {
        var key = (data, (int)Math.Round(blur * 100), (int)Math.Round(vividness * 100));
        if (cache.TryGetValue(key, out var ready)) return ready;
        if (cache.Count > 40) cache.Clear();
        return cache[key] = Decode(data, blur, vividness);
    }

    /// <summary>Says why an image will not be accepted, before it goes into a theme. Runs away from the window.</summary>
    public static async Task Verify(byte[] data)
    {
        if (Animation.Possible(data)) await Animation.Verify(data);
        else if (await Task.Run(() => Decode(data, 0, 1)) == null) throw new ThemeException(Loc.T("Windows could not open this image, or it is too large.", "O Windows não conseguiu abrir esta imagem, ou ela é grande demais."));
    }

    static BitmapSource? Decode(byte[] data, double blur, double vividness)
    {
        try
        {
            // The size comes first, without decoding: a small file can hide a giant image.
            var probe = BitmapDecoder.Create(new MemoryStream(data), BitmapCreateOptions.DelayCreation, BitmapCacheOption.None).Frames[0];
            int w = probe.PixelWidth, h = probe.PixelHeight;
            if ((long)w * h > MaxPixels) return null;
            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            int side = blur > 0 ? MaxSide / 2 : MaxSide; // a frosted image has no fine detail to keep
            if (Math.Max(w, h) > side) { if (w >= h) bitmap.DecodePixelWidth = side; else bitmap.DecodePixelHeight = side; }
            bitmap.Rotation = Turned(probe);
            bitmap.StreamSource = new MemoryStream(data);
            bitmap.EndInit();
            var source = new FormatConvertedBitmap(bitmap, PixelFormats.Pbgra32, null, 0);
            (w, h) = (source.PixelWidth, source.PixelHeight);
            var pixels = new byte[w * h * 4];
            source.CopyPixels(pixels, w * 4, 0);
            return Finish(pixels, w, h, blur, vividness);
        }
        catch (Exception e) when (e is NotSupportedException or IOException or ArgumentException or OverflowException or InvalidOperationException or System.Runtime.InteropServices.COMException) { return null; }
    }

    /// <summary>Applies the effects to these pixels, which are changed.</summary>
    public static BitmapSource Finish(byte[] pixels, int w, int h, double blur, double vividness)
    {
        PixelEffects.Vividness(pixels, vividness);
        pixels = PixelEffects.Blur(pixels, w, h, (int)Math.Round(blur * blur * Math.Max(w, h) * 0.04 + (blur > 0 ? 1 : 0)));
        var result = BitmapSource.Create(w, h, 96, 96, PixelFormats.Pbgra32, null, pixels, w * 4);
        result.Freeze();
        return result;
    }

    /// <summary>Phones store photos lying down, with a note about how to turn them.</summary>
    static Rotation Turned(BitmapFrame frame)
    {
        try
        {
            return (frame.Metadata as BitmapMetadata)?.GetQuery("System.Photo.Orientation") switch { (ushort)3 => Rotation.Rotate180, (ushort)6 => Rotation.Rotate90, (ushort)8 => Rotation.Rotate270, _ => Rotation.Rotate0 };
        }
        catch (Exception e) when (e is NotSupportedException or IOException or ArgumentException or InvalidOperationException or System.Runtime.InteropServices.COMException) { return Rotation.Rotate0; }
    }
}

/// <summary>
/// The three images, one over the other. Takes the size of whatever it is behind, never the size of the images.
/// Animations only run while this is on screen.
/// </summary>
public sealed class LayerStack : Grid
{
    sealed record Playing(ImageBrush Brush, Animation Animation, ImageLayer Layer) { public int Frame = -1; }

    readonly DispatcherTimer clock = new(DispatcherPriority.Render) { Interval = TimeSpan.FromMilliseconds(40) };
    readonly List<Playing> playing = [];
    LayerSet? layers;
    int round;

    public LayerStack()
    {
        ClipToBounds = true; IsHitTestVisible = false;
        SizeChanged += (_, _) => Lay();
        IsVisibleChanged += (_, _) => Run();
        Unloaded += (_, _) => clock.Stop();
        Loaded += (_, _) => Run();
        clock.Tick += (_, _) => Step();
    }

    public void Apply(AppTheme theme, LayerSet layers)
    {
        this.layers = layers;
        Children.Clear(); playing.Clear();
        int mine = ++round;
        foreach (var layer in layers.All)
        {
            var shape = new Rectangle { Opacity = 1 - layer.Transparency };
            RenderOptions.SetBitmapScalingMode(shape, BitmapScalingMode.HighQuality);
            Children.Add(shape);
            if (layer.Image == null || !theme.Files.TryGetValue(layer.Image, out var data)) continue;
            if (Animation.Possible(data))
            {
                var loading = Animation.Load(data);
                if (loading.IsCompleted) Play(shape, layer, loading.Result);
                else loading.ContinueWith(a => { if (round == mine) { Play(shape, layer, a.Result); Lay(); Run(); } }, TaskScheduler.FromCurrentSynchronizationContext());
            }
            else if (LayerImages.Get(data, layer.Blur, layer.Vividness) is { } image) shape.Fill = Brush(image);
        }
        Lay(); Run();
    }

    static ImageBrush Brush(ImageSource image) => new(image) { ViewportUnits = BrushMappingMode.Absolute, Stretch = Stretch.Fill };

    void Play(Rectangle shape, ImageLayer layer, Animation? animation)
    {
        if (animation == null) return;
        var p = new Playing(Brush(animation.Get(0, layer.Blur, layer.Vividness)), animation, layer);
        shape.Fill = p.Brush;
        if (animation.Count > 1) playing.Add(p);
    }

    void Run()
    {
        if (playing.Count > 0 && IsVisible) { Step(); clock.Start(); } else clock.Stop();
    }

    void Step()
    {
        foreach (var p in playing)
        {
            int frame = p.Animation.FrameAt(Environment.TickCount64);
            if (frame == p.Frame) continue;
            p.Frame = frame;
            p.Brush.ImageSource = p.Animation.Get(frame, p.Layer.Blur, p.Layer.Vividness);
        }
    }

    void Lay()
    {
        if (layers == null || ActualWidth < 1 || ActualHeight < 1) return;
        foreach (var (layer, child) in layers.All.Zip(Children.Cast<Rectangle>()))
        {
            if (child.Fill is not ImageBrush { ImageSource: BitmapSource image } brush) continue;
            double w = ActualWidth, h = ActualHeight, sx = w / image.PixelWidth, sy = h / image.PixelHeight;
            if (layer.Fit == ImageFit.Cover) sx = sy = Math.Max(sx, sy);
            else if (layer.Fit == ImageFit.Contain) sx = sy = Math.Min(sx, sy);
            double iw = image.PixelWidth * sx * layer.Zoom, ih = image.PixelHeight * sy * layer.Zoom;
            // At -1 and 1 the image has just left the frame.
            brush.Viewport = new Rect((w - iw) / 2 + layer.X * (w + iw) / 2, (h - ih) / 2 + layer.Y * (h + ih) / 2, iw, ih);
        }
    }
}
