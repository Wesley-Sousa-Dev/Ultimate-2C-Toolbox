using Ultimate2CBattery;

/// <summary>Reading of the patch tool's output (texts copied from the real tool) and the retry/restore sequence.</summary>
static class FirmwareTests
{
    const string Controller = "  Controller on the USB cable: firmware 1.06, not patched.\r\n", Dongle = "  Dongle alone (controller off or on cable): firmware 1.00, not patched.\r\n";
    const string Ok = "writing 100 %\n Written and read back: OK.", Fail = "\r  writing 40 %\n  Writing failed. The device stays in update mode", Refuse = "The two reads differ: nothing is done.";

    static async Task<(WriteResult, string)> Write(bool restore, params (int, string)[] answers)
    {
        var calls = new List<string>(); int i = 0;
        var r = await FirmwareWriter.Write("controller", restore, a => { calls.Add(a.Split('-')[0]); return Task.FromResult(answers[Math.Min(i++, answers.Length - 1)]); }, _ => { }, () => Task.CompletedTask);
        return (r.Result, string.Join(",", calls));
    }

    public static async Task Run()
    {
        var s = PatchToolStatus.Parse(Controller + Dongle);
        Check.Equal("finds both", (s.Pad, s.PadPatched, s.Dongle, s.DonglePatched, s.Ready), ((double?)1.06, false, (double?)1.0, false, true));
        s = PatchToolStatus.Parse(Controller.Replace("1.06, not patched", "1.09, patched") + Dongle.Replace("not patched", "patched"));
        Check.Equal("already patched", (s.PadPatched, s.DonglePatched, s.Ready), (true, true, true));
        Check.Equal("dongle 1.03", PatchToolStatus.Parse(Controller + Dongle.Replace("1.00", "1.03")).DongleOk, false);
        Check.Equal("controller 1.10", PatchToolStatus.Parse(Controller.Replace("1.06", "1.10") + Dongle).PadOk, false);
        Check.Equal("unreadable version", PatchToolStatus.Parse(Controller.Replace("1.06", "?") + Dongle).PadOk, false);
        Check.Equal("two controllers", PatchToolStatus.Parse(Controller + Controller + Dongle).Ready, false);
        Check.Equal("no cable", PatchToolStatus.Parse("  Dongle with the controller connected: firmware 1.00.\n  Battery: 95 %").Wireless, true);
        Check.Equal("progress", (FirmwareWriter.Progress("read 1/2 50 %", false), FirmwareWriter.Progress("read 1/2 100 %\r  writing 50 %", false), FirmwareWriter.Progress("read 2/2 100 %", true)), (17.5, 85.0, 94.0));

        Check.Equal("writes at the first try", await Write(false, (0, Ok)), (WriteResult.Done, "patch"));
        Check.Equal("fails, then works", await Write(false, (1, Fail), (0, Ok)), (WriteResult.Done, "patch,patch"));
        Check.Equal("refuses before writing", await Write(false, (1, Refuse)), (WriteResult.NotWritten, "patch"));
        Check.Equal("fails 3 times and restores", await Write(false, (1, Fail), (1, Fail), (1, Fail), (0, Ok)), (WriteResult.RolledBack, "patch,patch,patch,restore"));
        Check.Equal("fails and then cannot find the device", await Write(false, (1, Fail), (1, "Nothing found."), (1, "Nothing found."), (0, Ok)), (WriteResult.RolledBack, "patch,patch,patch,restore"));
        Check.Equal("nothing works", (await Write(false, (1, Fail))).Item1, WriteResult.Stuck);
        Check.Equal("written, but slow to come back", await Write(false, (1, Ok + "\n The device did not come back yet")), (WriteResult.Done, "patch"));
        Check.Equal("restore fails", await Write(true, (1, Fail)), (WriteResult.Stuck, "restore,restore,restore"));
    }
}
