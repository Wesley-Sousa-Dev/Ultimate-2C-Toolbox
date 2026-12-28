using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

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
            PixelEffects.Vividness(pixels, vividness);
            pixels = PixelEffects.Blur(pixels, w, h, (int)Math.Round(blur * blur * Math.Max(w, h) * 0.04 + (blur > 0 ? 1 : 0)));
            var result = BitmapSource.Create(w, h, 96, 96, PixelFormats.Pbgra32, null, pixels, w * 4);
            result.Freeze();
            return result;
        }
        catch (Exception e) when (e is NotSupportedException or IOException or ArgumentException or OverflowException or InvalidOperationException or System.Runtime.InteropServices.COMException) { return null; }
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

/// <summary>The three images, one over the other. Takes the size of whatever it is behind, never the size of the images.</summary>
public sealed class LayerStack : Grid
{
    LayerSet? layers;
    AppTheme? theme;

    public LayerStack() { ClipToBounds = true; IsHitTestVisible = false; SizeChanged += (_, _) => Lay(); }

    public void Apply(AppTheme theme, LayerSet layers)
    {
        this.theme = theme; this.layers = layers;
        Children.Clear();
        foreach (var layer in layers.All)
        {
            var image = layer.Image != null && theme.Files.TryGetValue(layer.Image, out var data) ? LayerImages.Get(data, layer.Blur, layer.Vividness) : null;
            var shape = new Rectangle { Opacity = 1 - layer.Transparency };
            if (image != null) shape.Fill = new ImageBrush(image) { ViewportUnits = BrushMappingMode.Absolute, Stretch = Stretch.Fill };
            RenderOptions.SetBitmapScalingMode(shape, BitmapScalingMode.HighQuality);
            Children.Add(shape);
        }
        Lay();
    }

    void Lay()
    {
        if (layers == null || theme == null || ActualWidth < 1 || ActualHeight < 1) return;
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
