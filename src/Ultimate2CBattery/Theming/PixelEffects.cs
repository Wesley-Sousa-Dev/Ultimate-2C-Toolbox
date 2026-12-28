namespace Ultimate2CBattery;

/// <summary>Effects over premultiplied BGRA pixels, done once per change instead of on every frame.</summary>
public static class PixelEffects
{
    /// <summary>0 is gray, 1 leaves it as it is, 2 doubles the distance from gray.</summary>
    public static void Vividness(byte[] p, double amount)
    {
        if (amount == 1) return;
        for (int i = 0; i + 3 < p.Length; i += 4)
        {
            double gray = p[i] * 0.114 + p[i + 1] * 0.587 + p[i + 2] * 0.299;
            for (int c = 0; c < 3; c++) p[i + c] = (byte)Math.Clamp(Math.Round(gray + (p[i + c] - gray) * amount), 0, p[i + 3]); // never above alpha
        }
    }

    /// <summary>Frosted look: three box blurs, close to a Gaussian. The edges repeat, so the image does not fade at the border.</summary>
    public static byte[] Blur(byte[] p, int width, int height, int radius)
    {
        if (radius < 1) return p;
        byte[] a = p, b = new byte[p.Length];
        for (int pass = 0; pass < 3; pass++)
        {
            Box(a, b, height, width, width * 4, 4, radius);
            if (pass == 0) a = new byte[p.Length]; // the original is not changed
            Box(b, a, width, height, 4, width * 4, radius);
        }
        return a;
    }

    static void Box(byte[] from, byte[] to, int lines, int length, int lineStep, int step, int radius) => Parallel.For(0, lines, line =>
    {
        int size = radius * 2 + 1;
        for (int c = 0; c < 4; c++)
        {
            int start = line * lineStep + c, sum = 0;
            int At(int i) => from[start + Math.Clamp(i, 0, length - 1) * step];
            for (int i = -radius; i <= radius; i++) sum += At(i);
            for (int i = 0; i < length; i++)
            {
                to[start + i * step] = (byte)((sum + size / 2) / size);
                sum += At(i + radius + 1) - At(i - radius);
            }
        }
    });
}
