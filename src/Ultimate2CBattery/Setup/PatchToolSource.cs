using System.IO;
using System.Net.Http;
using System.Reflection;
using System.Security.Cryptography;

namespace Ultimate2CBattery;

public enum PatchToolOrigin { GitHub, Bundled }

/// <summary>The patch tool in memory, already checked against <see cref="PatchToolSource.Sha256"/>.</summary>
public sealed record PatchTool(byte[] Bytes, PatchToolOrigin Origin)
{
    public string Credit => Origin == PatchToolOrigin.GitHub
        ? Loc.T($"Battery patch v{PatchToolSource.Version} by Ghermin, downloaded from GitHub", $"Patch de bateria v{PatchToolSource.Version} por Ghermin, baixado do GitHub")
        : Loc.T($"Battery patch v{PatchToolSource.Version} by Ghermin, bundled copy", $"Patch de bateria v{PatchToolSource.Version} por Ghermin, cópia incluída");

    /// <summary>Writes the tool to disk. The final name only ever holds a complete, verified file.</summary>
    public void SaveTo(string path)
    {
        if (!PatchToolSource.IsGenuine(Bytes)) throw new InvalidDataException("Unverified patch tool");
        string partial = path + ".tmp";
        try { File.WriteAllBytes(partial, Bytes); File.Move(partial, path, overwrite: true); }
        catch { File.Delete(partial); throw; }
    }
}

/// <summary>
/// Gets Ghermin's patch tool: first from the author's GitHub release, otherwise from the copy inside this program.
/// The version is pinned on purpose: this tool writes firmware, so a newer or different file is never run without review.
/// Moving to another version means changing <see cref="Version"/>, <see cref="Sha256"/> and the bundled copy together.
/// </summary>
public sealed class PatchToolSource(Func<CancellationToken, Task<byte[]>> download, Func<byte[]?> bundled, TimeSpan timeout)
{
    public const string Version = "1.0.0";
    public const string Url = "https://github.com/Ghermin/8bitdo-2c-battery-patch/releases/download/v" + Version + "/8bitdo-2c-battery-patch.exe";
    public const string Sha256 = "9576ce56bf188496a0ccad3f26b5bb73edcb5407b8e84246e70ffe17dba9472b";
    const int MaxBytes = 2 * 1024 * 1024;

    public PatchToolSource() : this(DownloadFromGitHub, ReadBundled, TimeSpan.FromSeconds(15)) { }

    public static bool IsGenuine(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes)).Equals(Sha256, StringComparison.OrdinalIgnoreCase);

    /// <summary>Returns a verified tool, or throws <see cref="InvalidDataException"/> if not even the bundled copy is intact. Writes nothing to disk.</summary>
    public async Task<PatchTool> Get()
    {
        if (await TryDownload() is { } fresh && IsGenuine(fresh)) return new(fresh, PatchToolOrigin.GitHub);
        if (bundled() is { } copy && IsGenuine(copy)) return new(copy, PatchToolOrigin.Bundled);
        throw new InvalidDataException(Loc.T(
            "The patch tool could not be downloaded, and the copy inside this installer is damaged or was changed, so it will not be used. Download the installer again.",
            "Não foi possível baixar a ferramenta de patch, e a cópia incluída neste instalador está danificada ou foi alterada, então não será usada. Baixe o instalador de novo."));
    }

    async Task<byte[]?> TryDownload()
    {
        using var limit = new CancellationTokenSource(timeout);
        // WaitAsync keeps the time limit even if the download ignores the cancellation.
        try { return await Task.Run(() => download(limit.Token)).WaitAsync(limit.Token); }
        catch (Exception) { return null; } // offline, blocked, removed, too big or too slow: the bundled copy takes over
    }

    static async Task<byte[]> DownloadFromGitHub(CancellationToken cancel)
    {
        using var http = new HttpClient { MaxResponseContentBufferSize = MaxBytes };
        http.DefaultRequestHeaders.UserAgent.ParseAdd("Ultimate2CBattery-Setup");
        return await http.GetByteArrayAsync(Url, cancel);
    }

    static byte[]? ReadBundled()
    {
        using var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("patch.exe");
        if (s == null) return null;
        using var m = new MemoryStream();
        s.CopyTo(m);
        return m.ToArray();
    }
}
