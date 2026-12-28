using System.IO;
using System.Runtime.CompilerServices;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Ultimate2CBattery;

/// <summary>
/// An animated GIF or WebP, ready to play. Windows decodes each image; here are the limits: frames, size and total memory. Large
/// animations are reduced and very long ones lose some frames, so none of them can weigh on the PC.
/// </summary>
public sealed class Animation
{
    const int MaxShown = 240, MaxSide = 1000;
    const long MaxWork = 900_000_000, Memory = 48 << 20;

    readonly List<byte[]> frames = [];
    readonly List<int> ends = []; // when each frame ends, in milliseconds
    readonly Dictionary<(int, int), BitmapSource?[]> ready = [];
    int width, height;

    public int Count => frames.Count;

    static readonly ConditionalWeakTable<byte[], Task<Animation?>> known = [];

    public static bool Possible(byte[] data) => WebP.IsAnimated(data) || (data.Length > 4 && data[0] == 'G' && data[1] == 'I' && data[2] == 'F');

    /// <summary>Decodes away from the window, once per file. The result is null if Windows cannot open it.</summary>
    public static Task<Animation?> Load(byte[] data) => known.GetValue(data, d => Task.Run(() =>
    {
        try { return Decode(d); }
        catch (Exception e) when (e is ThemeException or NotSupportedException or IOException or ArgumentException or OverflowException or InvalidOperationException or System.Runtime.InteropServices.COMException) { return null; }
    }));

    /// <summary>Says why a file will not be accepted, before it goes into a theme.</summary>
    public static async Task Verify(byte[] data)
    {
        if (await Task.Run(() => Decode(data)) is null) throw Unreadable();
    }

    static ThemeException Unreadable() => new(Loc.T("Windows could not open this image.", "O Windows não conseguiu abrir esta imagem."));

    sealed record Piece(int X, int Y, int W, int H, int Ms, bool Blend, AfterFrame After, Func<BitmapSource> Open);

    static Animation? Decode(byte[] data)
    {
        var (w, h, pieces) = WebP.IsAnimated(data) ? FromWebP(data) : FromGif(data);
        if (pieces.Count == 0 || w < 1 || h < 1) return null;
        if ((long)w * h * pieces.Count > MaxWork || (long)w * h > 40_000_000)
            throw new ThemeException(Loc.T("This animation is too heavy: use a smaller or shorter one.", "Esta animação é pesada demais: use uma menor ou mais curta."));

        int step = (pieces.Count + MaxShown - 1) / MaxShown, shown = (pieces.Count + step - 1) / step;
        double scale = Math.Min(1, Math.Min((double)MaxSide / Math.Max(w, h), Math.Sqrt(Memory / (shown * 4.0 * w * h))));
        var result = new Animation { width = Math.Max(1, (int)(w * scale)), height = Math.Max(1, (int)(h * scale)) };
        var canvas = new FrameCanvas(w, h);
        int time = 0;
        for (int i = 0; i < pieces.Count; i++)
        {
            var p = pieces[i];
            var image = new FormatConvertedBitmap(p.Open(), PixelFormats.Pbgra32, null, 0);
            int iw = image.PixelWidth, ih = image.PixelHeight;
            if ((long)iw * ih > 40_000_000) return null;
            var pixels = new byte[iw * ih * 4];
            image.CopyPixels(pixels, iw * 4, 0);
            byte[] full = canvas.Next(pixels, p.X, p.Y, iw, ih, p.Blend, p.After);
            time += p.Ms < 20 ? 100 : p.Ms; // what browsers do with files that ask for no pause
            if (i % step == 0) { result.frames.Add(Reduce(full, w, h, result.width, result.height)); result.ends.Add(time); }
            else result.ends[^1] = time;
        }
        return result;
    }

    static byte[] Reduce(byte[] pixels, int w, int h, int nw, int nh)
    {
        if (w == nw && h == nh) return (byte[])pixels.Clone();
        var small = new TransformedBitmap(BitmapSource.Create(w, h, 96, 96, PixelFormats.Pbgra32, null, pixels, w * 4), new ScaleTransform((double)nw / w, (double)nh / h));
        var result = new byte[nw * nh * 4];
        int cw = Math.Min(nw, small.PixelWidth), ch = Math.Min(nh, small.PixelHeight);
        small.CopyPixels(new(0, 0, cw, ch), result, nw * 4, 0);
        return result;
    }

    static (int, int, List<Piece>) FromWebP(byte[] data)
    {
        var (w, h, frames) = WebP.Split(data);
        return (w, h, [.. frames.Select(f => new Piece(f.X, f.Y, f.Width, f.Height, f.Milliseconds, f.Blend, f.Clear ? AfterFrame.Clear : AfterFrame.Keep,
            () => BitmapDecoder.Create(new MemoryStream(f.Still), BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad).Frames[0]))]);
    }

    static (int, int, List<Piece>) FromGif(byte[] data)
    {
        var gif = new GifBitmapDecoder(new MemoryStream(data), BitmapCreateOptions.PreservePixelFormat | BitmapCreateOptions.DelayCreation, BitmapCacheOption.None);
        static int Read(BitmapMetadata? m, string query) { try { return Convert.ToInt32(m?.GetQuery(query) ?? 0); } catch (Exception e) when (e is NotSupportedException or IOException or ArgumentException or InvalidOperationException or System.Runtime.InteropServices.COMException) { return 0; } }
        var pieces = new List<Piece>();
        for (int i = 0; i < Math.Min(gif.Frames.Count, WebP.MaxFrames); i++)
        {
            var f = gif.Frames[i]; var m = f.Metadata as BitmapMetadata;
            pieces.Add(new(Read(m, "/imgdesc/Left"), Read(m, "/imgdesc/Top"), f.PixelWidth, f.PixelHeight, Read(m, "/grctlext/Delay") * 10, true,
                Read(m, "/grctlext/Disposal") switch { 2 => AfterFrame.Clear, 3 => AfterFrame.Restore, _ => AfterFrame.Keep }, () => f));
        }
        int w = Read(gif.Metadata, "/logscrdesc/Width"), h = Read(gif.Metadata, "/logscrdesc/Height");
        if (w == 0 || h == 0) (w, h) = (pieces.Max(p => p.X + p.W), pieces.Max(p => p.Y + p.H));
        return (w, h, pieces);
    }

    public int FrameAt(long now)
    {
        int at = ends.BinarySearch((int)(now % ends[^1]) + 1);
        return at < 0 ? ~at : at;
    }

    /// <summary>The effects are applied to each frame the first time it shows up.</summary>
    public BitmapSource Get(int frame, double blur, double vividness)
    {
        var key = ((int)Math.Round(blur * 100), (int)Math.Round(vividness * 100));
        if (!ready.TryGetValue(key, out var done))
        {
            if (ready.Count > 2) ready.Clear(); // leftovers from moving a slider
            ready[key] = done = new BitmapSource?[frames.Count];
        }
        return done[frame] ??= LayerImages.Finish((byte[])frames[frame].Clone(), width, height, blur, vividness);
    }
}
