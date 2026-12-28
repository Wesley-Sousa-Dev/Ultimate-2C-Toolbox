using System.Buffers.Binary;
using System.IO;
using System.Text;

namespace Ultimate2CBattery;

/// <summary>One frame of an animated WebP. Still is a complete WebP file with just this frame.</summary>
public sealed record WebPFrame(int X, int Y, int Width, int Height, int Milliseconds, bool Blend, bool Clear, byte[] Still);

/// <summary>
/// Takes animated WebP files apart and puts them together. Only the container is handled here, with every size checked; the
/// images are decoded by Windows, one still at a time.
/// </summary>
public static class WebP
{
    public const int MaxFrames = 2000;

    static bool Is(byte[] d, int at, string name) => Encoding.ASCII.GetString(d, at, 4) == name;
    static int U24(ReadOnlySpan<byte> d) => d[0] | d[1] << 8 | d[2] << 16;

    public static bool IsAnimated(byte[] d) => d.Length > 30 && Is(d, 0, "RIFF") && Is(d, 8, "WEBP") && Is(d, 12, "VP8X") && (d[20] & 2) != 0;

    static IEnumerable<(string Name, int Start, int Length)> Chunks(byte[] d, int from, int to)
    {
        for (int at = from; at + 8 <= to;)
        {
            uint length = BinaryPrimitives.ReadUInt32LittleEndian(d.AsSpan(at + 4));
            if (length > to - at - 8) yield break; // cut or damaged file: use what came before
            yield return (Encoding.ASCII.GetString(d, at, 4), at + 8, (int)length);
            at += 8 + (int)length + (int)(length & 1);
        }
    }

    public static (int Width, int Height, List<WebPFrame> Frames) Split(byte[] d)
    {
        int width = U24(d.AsSpan(24)) + 1, height = U24(d.AsSpan(27)) + 1;
        var frames = new List<WebPFrame>();
        foreach (var (name, start, length) in Chunks(d, 12, d.Length))
        {
            if (name != "ANMF" || length < 24) continue;
            var h = d.AsSpan(start, 16);
            int x = U24(h) * 2, y = U24(h[3..]) * 2, w = U24(h[6..]) + 1, hgt = U24(h[9..]) + 1, ms = U24(h[12..]), flags = h[15];
            if (x + w > width || y + hgt > height) continue;
            var parts = Chunks(d, start + 16, start + length).Where(c => c.Name is "ALPH" or "VP8 " or "VP8L").Select(c => (c.Name, d[c.Start..(c.Start + c.Length)])).ToList();
            if (parts.Count == 0) continue;
            frames.Add(new(x, y, w, hgt, ms, (flags & 2) == 0, (flags & 1) != 0, File(w, hgt, false, parts)));
            if (frames.Count == MaxFrames) break;
        }
        return (width, height, frames);
    }

    /// <summary>Joins stills of the same size into an animation that repeats forever.</summary>
    public static byte[] Join(int width, int height, IEnumerable<byte[]> stills, int milliseconds)
    {
        var chunks = new List<(string, byte[])> { ("ANIM", new byte[6]) };
        foreach (byte[] still in stills)
        {
            using var frame = new MemoryStream();
            var head = new byte[16];
            Put24(head, 6, width - 1); Put24(head, 9, height - 1); Put24(head, 12, milliseconds); head[15] = 2; // replaces the previous frame instead of blending
            frame.Write(head);
            foreach (var (name, start, length) in Chunks(still, 12, still.Length)) if (name is "ALPH" or "VP8 " or "VP8L") Chunk(frame, name, still.AsSpan(start, length));
            chunks.Add(("ANMF", frame.ToArray()));
        }
        return File(width, height, true, chunks);
    }

    static byte[] File(int width, int height, bool animated, IEnumerable<(string Name, byte[] Data)> chunks)
    {
        using var body = new MemoryStream();
        body.Write("WEBP"u8);
        var head = new byte[10];
        head[0] = (byte)(0x10 | (animated ? 2 : 0)); // alpha
        Put24(head, 4, width - 1); Put24(head, 7, height - 1);
        Chunk(body, "VP8X", head);
        foreach (var (name, data) in chunks) Chunk(body, name, data);
        using var file = new MemoryStream();
        Chunk(file, "RIFF", body.ToArray());
        return file.ToArray();
    }

    static void Chunk(Stream to, string name, ReadOnlySpan<byte> data)
    {
        to.Write(Encoding.ASCII.GetBytes(name));
        Span<byte> length = stackalloc byte[4];
        BinaryPrimitives.WriteInt32LittleEndian(length, data.Length);
        to.Write(length); to.Write(data);
        if (data.Length % 2 == 1) to.WriteByte(0);
    }

    static void Put24(byte[] d, int at, int v) { d[at] = (byte)v; d[at + 1] = (byte)(v >> 8); d[at + 2] = (byte)(v >> 16); }
}
