namespace Ultimate2CBattery;

public enum AfterFrame { Keep, Clear, Restore }

/// <summary>Animated files store only what changes between frames; this puts each complete frame together (premultiplied BGRA).</summary>
public sealed class FrameCanvas(int width, int height)
{
    byte[] canvas = new byte[width * height * 4];

    /// <summary>Returns the complete frame, valid only until the next call.</summary>
    public byte[] Next(byte[] frame, int x, int y, int w, int h, bool blend, AfterFrame after)
    {
        byte[]? before = after == AfterFrame.Restore ? (byte[])canvas.Clone() : null;
        Clear();
        int left = Math.Max(0, -x), right = Math.Min(w, width - x);
        for (int row = Math.Max(0, -y); row < Math.Min(h, height - y); row++)
            for (int col = left; col < right; col++)
            {
                int from = (row * w + col) * 4, to = ((y + row) * width + x + col) * 4, alpha = frame[from + 3];
                if (!blend || alpha == 255) { for (int c = 0; c < 4; c++) canvas[to + c] = frame[from + c]; }
                else if (alpha > 0) for (int c = 0; c < 4; c++) canvas[to + c] = (byte)Math.Min(255, frame[from + c] + (canvas[to + c] * (255 - alpha) + 127) / 255);
            }
        if (after == AfterFrame.Clear) pending = (x, y, w, h);
        if (before == null) return canvas;
        byte[] shown = canvas; canvas = before;
        return shown;
    }

    (int X, int Y, int W, int H)? pending;

    void Clear()
    {
        if (pending is not var (x, y, w, h)) return;
        pending = null;
        int left = Math.Max(0, x), length = Math.Min(width, x + w) - left;
        if (length > 0) for (int row = Math.Max(0, y); row < Math.Min(height, y + h); row++) Array.Clear(canvas, (row * width + left) * 4, length * 4);
    }
}
