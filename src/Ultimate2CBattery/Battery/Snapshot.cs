namespace Ultimate2CBattery;

public enum Link { None, Dongle, DInput, Bluetooth, Cable }

/// <summary>What is known about the controller right now. A null Percent means no valid reading: a value is never made up.</summary>
public readonly record struct Snapshot(Link Link, int? Percent, bool Charging);

/// <summary>Every notification the app can show. Themes refer to these names, so never rename them.</summary>
public enum NoticeKind { Connected, Disconnected, Battery, LowBattery, CriticalBattery, Charging, Charged, Turbo }

/// <summary>One on-screen notification.</summary>
public sealed record Notice(NoticeKind Kind, string Text, int? Percent)
{
    public bool Charging => Kind is NoticeKind.Charging or NoticeKind.Charged;
}
