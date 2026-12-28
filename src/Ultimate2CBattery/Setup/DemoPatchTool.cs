namespace Ultimate2CBattery;

/// <summary>Canned answers to walk through the wizard without touching any device (--demo=ok|fail|incompatible).</summary>
static class DemoPatchTool
{
    public static Func<string, Action<string>?, Task<(int Exit, string Output)>> Runner(string scenario)
    {
        bool controller = false, dongle = false;
        int looks = 0;
        return async (args, progress) =>
        {
            if (args.StartsWith("status"))
            {
                await Task.Delay(300);
                string d = $"  Dongle alone (controller off or on cable): firmware {(scenario == "incompatible" ? "1.03" : "1.00")}, {(dongle ? "" : "not ")}patched.\n";
                return (0, looks++ < 2 ? d : $"  Controller on the USB cable: firmware {(controller ? "1.09" : "1.06")}, {(controller ? "" : "not ")}patched.\n" + d);
            }

            bool dry = args.Contains("--dry-run"), restore = args.StartsWith("restore");
            string output = "";
            foreach (string step in dry ? new[] { "read 1/2", "read 2/2" } : ["read 1/2", "read 2/2", "writing"])
                for (int i = 0; i <= 100; i += 20)
                {
                    output += $"\r  {step} {i} %";
                    progress?.Invoke(output);
                    await Task.Delay(60);
                    if (step == "writing" && i == 40 && scenario == "fail" && !restore) return (1, output + "\n  Writing failed. The device stays in update mode");
                }
            if (!dry)
            {
                if (args.Contains("controller")) controller = !restore; else dongle = !restore;
                output += "\n  Written and read back: OK.";
            }
            return (0, output);
        };
    }
}
