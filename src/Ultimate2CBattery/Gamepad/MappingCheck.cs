namespace Ultimate2CBattery;

/// <summary>Accumulates samples: which buttons showed up and how many times each one was pressed again.</summary>
public sealed class PressStats
{
    Btn previous;
    readonly Dictionary<Btn, int> presses = [];
    public Btn Seen { get; private set; }

    public void Add(Btn now)
    {
        Btn rising = now & ~previous;
        foreach (var (b, _) in GamepadReader.Names) if (rising.HasFlag(b)) presses[b] = presses.GetValueOrDefault(b) + 1;
        Seen |= now;
        previous = now;
    }

    /// <summary>Presses of the most repeated button.</summary>
    public int MaxPresses => presses.Count == 0 ? 0 : presses.Values.Max();
    public bool Repeating => MaxPresses >= 3;
}

public enum MapMode { Single, Combo, Turbo, AutoTurbo, Clear }

/// <summary>The last mapping of L4 or R4 that passed the test. Stored in config.json.</summary>
public sealed record PaddleConfig(MapMode Mode, Btn Buttons, DateTime ConfirmedAt, bool TurboLost = false);

public static class MappingCheck
{
    /// <summary>Compares what reached the PC with what was chosen. Returns null if it is right, or the reason.</summary>
    public static string? Verify(MapMode mode, Btn chosen, PressStats held, PressStats released)
    {
        if (mode == MapMode.Clear) return held.Seen == 0 ? null : Loc.T($"Still received {GamepadReader.Text(held.Seen)}: the button is still mapped.", $"Ainda chegou {GamepadReader.Text(held.Seen)}: o botão continua mapeado.");
        if (held.Seen == 0) return Loc.T("No button reached the PC.", "Nenhum botão chegou ao PC.");
        if (held.Seen != chosen) return Loc.T($"Received {GamepadReader.Text(held.Seen)}, but you chose {GamepadReader.Text(chosen)}.", $"Chegou {GamepadReader.Text(held.Seen)}, mas o escolhido foi {GamepadReader.Text(chosen)}.");
        switch (mode)
        {
            case MapMode.Turbo:
                if (!held.Repeating) return Loc.T("The button arrived, but without repeating: turbo is not on.", "O botão chegou, mas sem repetição: o turbo não está ativo.");
                return released.Repeating ? Loc.T("It kept repeating after you let go: this is auto turbo.", "A repetição continuou depois de soltar: está em turbo automático.") : null;
            case MapMode.AutoTurbo:
                if (!held.Repeating && !released.Repeating) return Loc.T("The button arrived, but without repeating: auto turbo is not on.", "O botão chegou, mas sem repetição: o turbo automático não está ativo.");
                return released.Repeating ? null : Loc.T("It stopped repeating when you let go: this is regular turbo.", "A repetição parou ao soltar: está em turbo comum.");
            default:
                return held.Repeating ? Loc.T("The button is repeating: turbo is on for it.", "O botão está se repetindo: há um turbo ativo nele.") : null;
        }
    }
}
