using Ultimate2CBattery;

static class InstallationTests
{
    /// <summary>Updating while the old copy is still closing.</summary>
    public static void Run()
    {
        var folder = Directory.CreateTempSubdirectory("u2c-");
        try
        {
            string source = Path.Combine(folder.FullName, "source"), target = Path.Combine(folder.FullName, "app.exe");
            File.WriteAllText(source, "new"); File.WriteAllText(target, "old");

            var held = new FileStream(target, FileMode.Open, FileAccess.Read, FileShare.Read);
            var release = Task.Run(() => { Thread.Sleep(500); held.Dispose(); });
            FileSwap.Replace(source, target, TimeSpan.FromSeconds(10));
            release.Wait();
            Check.Equal("update waits for the old copy to close", File.ReadAllText(target), "new");

            File.WriteAllText(target, "old");
            bool failed = false;
            using (new FileStream(target, FileMode.Open, FileAccess.Read, FileShare.Read))
                try { FileSwap.Replace(source, target, TimeSpan.FromMilliseconds(300)); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { failed = true; }
            Check.Equal("update that cannot replace: fails and keeps the old copy", $"{failed} {File.ReadAllText(target)}", "True old");
            Check.Equal("update leaves nothing behind", File.Exists(target + ".new"), false);
        }
        finally { folder.Delete(true); }
    }
}
