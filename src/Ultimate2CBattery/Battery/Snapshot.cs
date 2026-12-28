namespace Ultimate2CBattery;

public enum Link { None, Dongle, DInput, Bluetooth, Cable }
public enum Tone { Normal, Good, Warn, Critical }

/// <summary>What is known about the controller right now. A null Percent means no valid reading: a value is never made up.</summary>
public readonly record struct Snapshot(Link Link, int? Percent, bool Charging);

/// <summary>One on-screen notification.</summary>
public sealed record Notice(string Text, int? Percent, Tone Tone, bool Charging, bool Connected = true);
