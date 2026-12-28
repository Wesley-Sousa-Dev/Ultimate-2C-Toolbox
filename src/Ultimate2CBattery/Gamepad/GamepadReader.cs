using System.Runtime.InteropServices;

namespace Ultimate2CBattery;

[Flags]
public enum Btn : uint
{
    None = 0, Up = 1, Down = 2, Left = 4, Right = 8, Menu = 0x10, View = 0x20, LS = 0x40, RS = 0x80,
    LB = 0x100, RB = 0x200, Home = 0x400, A = 0x1000, B = 0x2000, X = 0x4000, Y = 0x8000, LT = 0x10000, RT = 0x20000,
}

/// <summary>Reads inputs through XInput. Ordinal 100 (undocumented) includes the Home button.</summary>
public static class GamepadReader
{
    [StructLayout(LayoutKind.Sequential)]
    struct State { public uint Packet; public ushort Buttons; public byte LT, RT; public short LX, LY, RX, RY; uint reserved; }

    [DllImport("xinput1_4.dll", EntryPoint = "#100")] static extern int GetStateEx(int user, out State s);
    [DllImport("xinput1_4.dll", EntryPoint = "XInputGetState")] static extern int GetState(int user, out State s);
    static bool ex = true;

    /// <summary>Buttons pressed right now on any XInput controller; null if there is none.</summary>
    public static Btn? Read()
    {
        Btn? all = null;
        for (int i = 0; i < 4; i++)
        {
            State s;
            int r;
            try { r = ex ? GetStateEx(i, out s) : GetState(i, out s); }
            catch (EntryPointNotFoundException) { ex = false; r = GetState(i, out s); }
            if (r != 0) continue;
            var b = (Btn)s.Buttons | (s.LT > 60 ? Btn.LT : 0) | (s.RT > 60 ? Btn.RT : 0);
            all = (all ?? Btn.None) | b;
        }
        return all;
    }

    public static readonly (Btn Button, string Name)[] Names =
    [
        (Btn.A, "A"), (Btn.B, "B"), (Btn.X, "X"), (Btn.Y, "Y"), (Btn.LB, "LB"), (Btn.RB, "RB"), (Btn.LT, "LT"), (Btn.RT, "RT"),
        (Btn.LS, "L3"), (Btn.RS, "R3"), (Btn.Up, "▲"), (Btn.Down, "▼"), (Btn.Left, "◀"), (Btn.Right, "▶"),
        (Btn.View, "View"), (Btn.Menu, "Menu"), (Btn.Home, "Home"),
    ];

    /// <summary>According to the manual, D-pad, View, Menu and Home do not support turbo.</summary>
    public const Btn NoTurbo = Btn.Up | Btn.Down | Btn.Left | Btn.Right | Btn.View | Btn.Menu | Btn.Home;

    public static string Text(Btn b) => b == 0 ? Loc.T("none", "nenhum") : string.Join(" + ", Names.Where(n => b.HasFlag(n.Button)).Select(n => n.Name));
}
