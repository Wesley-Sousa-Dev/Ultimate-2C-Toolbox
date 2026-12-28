using Ultimate2CBattery;

/// <summary>Checking of the L4/R4 mapping.</summary>
static class MappingTests
{
    static PressStats Presses(params Btn[] sequence) { var s = new PressStats(); foreach (var b in sequence) s.Add(b); return s; }

    public static void Run()
    {
        PressStats idle = Presses(0), y = Presses(Btn.Y, 0), many = Presses(Btn.Y, 0, Btn.Y, 0, Btn.Y, 0, Btn.Y);
        Check.Equal("right button", MappingCheck.Verify(MapMode.Single, Btn.Y, y, idle), null);
        Check.Equal("wrong button", MappingCheck.Verify(MapMode.Single, Btn.X, y, idle) != null, true);
        Check.Equal("combo", MappingCheck.Verify(MapMode.Combo, Btn.A | Btn.B, Presses(Btn.A, Btn.A | Btn.B, 0), idle), null);
        Check.Equal("incomplete combo", MappingCheck.Verify(MapMode.Combo, Btn.A | Btn.B, Presses(Btn.A, 0), idle) != null, true);
        Check.Equal("turbo", MappingCheck.Verify(MapMode.Turbo, Btn.Y, many, idle), null);
        Check.Equal("turbo that does not repeat", MappingCheck.Verify(MapMode.Turbo, Btn.Y, y, idle) != null, true);
        Check.Equal("turbo that does not stop", MappingCheck.Verify(MapMode.Turbo, Btn.Y, many, many) != null, true);
        Check.Equal("auto turbo", MappingCheck.Verify(MapMode.AutoTurbo, Btn.Y, many, many), null);
        Check.Equal("auto turbo that stops", MappingCheck.Verify(MapMode.AutoTurbo, Btn.Y, many, idle) != null, true);
        Check.Equal("cleared", MappingCheck.Verify(MapMode.Clear, 0, idle, idle), null);
        Check.Equal("not cleared", MappingCheck.Verify(MapMode.Clear, 0, y, idle) != null, true);
    }
}
