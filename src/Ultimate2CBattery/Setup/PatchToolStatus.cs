using System.Globalization;
using System.Text.RegularExpressions;

namespace Ultimate2CBattery;

/// <summary>What the "status" command of the patch tool reported.</summary>
public sealed record PatchToolStatus(double? Pad, bool PadPatched, double? Dongle, bool DonglePatched, int Pads, int Dongles, bool Wireless)
{
    static readonly Regex PadLine = new(@"Controller on the USB cable: firmware (\S+), (.+?)\.\s*$", RegexOptions.Multiline | RegexOptions.Compiled);
    static readonly Regex DongleLine = new(@"Dongle alone \([^)]*\): firmware (\S+), (.+?)\.\s*$", RegexOptions.Multiline | RegexOptions.Compiled);

    public static PatchToolStatus Parse(string output)
    {
        output = output.Replace("\r", "");
        var p = PadLine.Matches(output); var d = DongleLine.Matches(output);
        static double? V(MatchCollection m) => m.Count > 0 && double.TryParse(m[0].Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out double v) ? v : null;
        static bool Patched(MatchCollection m) => m.Count > 0 && m[0].Groups[2].Value == "patched";
        return new(V(p), Patched(p), V(d), Patched(d), p.Count, d.Count, output.Contains("Dongle with the controller connected"));
    }

    // The same limits the tool enforces; here they only serve to explain things before starting.
    public bool PadOk => Pads == 1 && Pad is > 0 and < 1.095;
    public bool DongleOk => Dongles == 1 && Dongle is > 0.995 and < 1.005;
    public bool Ready => PadOk && DongleOk;
}
