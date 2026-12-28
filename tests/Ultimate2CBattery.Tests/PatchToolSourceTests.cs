using System.Reflection;
using Ultimate2CBattery;

/// <summary>Only the pinned patch tool may ever be used, whatever the network or the bundled copy deliver. Never touches the network.</summary>
static class PatchToolSourceTests
{
    static byte[] Genuine()
    {
        using var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("patch.exe")!;
        using var m = new MemoryStream();
        s.CopyTo(m);
        return m.ToArray();
    }

    static byte[] Tampered() { var b = Genuine(); b[^1] ^= 1; return b; }

    static async Task<string> Get(Func<CancellationToken, Task<byte[]>> download, Func<byte[]?> bundled)
    {
        try
        {
            var tool = await new PatchToolSource(download, bundled, TimeSpan.FromMilliseconds(300)).Get();
            return PatchToolSource.IsGenuine(tool.Bytes) ? tool.Origin.ToString() : "UNVERIFIED";
        }
        catch (InvalidDataException) { return "refused"; }
    }

    public static async Task Run()
    {
        Task<byte[]> Offline(CancellationToken _) => throw new HttpRequestException("offline");
        Check.Equal("third_party copy matches the pinned hash", PatchToolSource.IsGenuine(Genuine()), true);
        Check.Equal("one changed bit is noticed", PatchToolSource.IsGenuine(Tampered()), false);
        Check.Equal("good download", await Get(_ => Task.FromResult(Genuine()), Genuine), "GitHub");
        Check.Equal("good download, damaged bundled copy", await Get(_ => Task.FromResult(Genuine()), Tampered), "GitHub");
        Check.Equal("download with the wrong hash", await Get(_ => Task.FromResult(Tampered()), Genuine), "Bundled");
        Check.Equal("empty download", await Get(_ => Task.FromResult(Array.Empty<byte>()), Genuine), "Bundled");
        Check.Equal("offline", await Get(Offline, Genuine), "Bundled");
        Check.Equal("download fails later", await Get(async c => { await Task.Delay(20, c); throw new IOException("reset"); }, Genuine), "Bundled");
        Check.Equal("timeout", await Get(async c => { await Task.Delay(Timeout.Infinite, c); return Genuine(); }, Genuine), "Bundled");
        Check.Equal("timeout with a download that ignores it", await Get(async _ => { await Task.Delay(5000, CancellationToken.None); return Genuine(); }, Genuine), "Bundled");
        Check.Equal("offline and tampered bundled copy", await Get(Offline, Tampered), "refused");
        Check.Equal("wrong download and tampered bundled copy", await Get(_ => Task.FromResult(Tampered()), Tampered), "refused");
        Check.Equal("offline and no bundled copy", await Get(Offline, () => null), "refused");

        string folder = Directory.CreateTempSubdirectory("u2c-tests-").FullName, path = Path.Combine(folder, "tool.exe");
        try
        {
            bool refused = false;
            try { new PatchTool(Tampered(), PatchToolOrigin.GitHub).SaveTo(path); } catch (InvalidDataException) { refused = true; }
            Check.Equal("an unverified tool never reaches the disk", (refused, Directory.GetFiles(folder).Length), (true, 0));
            File.WriteAllText(path, "something else");
            new PatchTool(Genuine(), PatchToolOrigin.Bundled).SaveTo(path);
            Check.Equal("saving replaces whatever was there", (PatchToolSource.IsGenuine(File.ReadAllBytes(path)), Directory.GetFiles(folder).Length), (true, 1));
        }
        finally { Directory.Delete(folder, true); }

        Check.Equal("credit", (new PatchTool([], PatchToolOrigin.GitHub).Credit, new PatchTool([], PatchToolOrigin.Bundled).Credit), ("Battery patch v1.0.0 by Ghermin, downloaded from GitHub", "Battery patch v1.0.0 by Ghermin, bundled copy"));
    }
}
