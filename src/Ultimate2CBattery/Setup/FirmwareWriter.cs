using System.Globalization;
using System.Text.RegularExpressions;

namespace Ultimate2CBattery;

public enum WriteResult { Done, NotWritten, RolledBack, Stuck }

/// <summary>Writes through the patch tool and, if a write fails halfway, retries and then restores the original firmware.</summary>
public static class FirmwareWriter
{
    public const int Tries = 3;

    public static bool WroteAndVerified(string output) => output.Contains("Written and read back: OK");
    /// <summary>Did writing actually start? Before that, the tool changes nothing and restarts the device normally.</summary>
    public static bool StartedWriting(string output) => output.Contains("Writing failed") || Regex.IsMatch(output, @"writing\s+\d+ %");

    /// <param name="device">"controller" or "dongle"</param>
    /// <param name="run">Runs the tool with these arguments and returns (exit code, output).</param>
    public static async Task<(WriteResult Result, string Output)> Write(string device, bool restore, Func<string, Task<(int Exit, string Output)>> run, Action<string> say, Func<Task> pause)
    {
        string verb = restore ? "restore" : "patch", output = "";
        bool dirty = false;
        for (int i = 1; i <= Tries; i++)
        {
            if (i > 1) { say(Loc.T($"Writing failed. Trying again ({i} of {Tries})…", $"A gravação falhou. Tentando de novo ({i} de {Tries})…")); await pause(); }
            (int exit, output) = await run($"{verb}-{device} --yes --lang en");
            if (exit == 0 || WroteAndVerified(output)) return (WriteResult.Done, output);
            dirty |= StartedWriting(output);
            if (!dirty) return (WriteResult.NotWritten, output); // refused before writing: nothing changed, retrying does not help
        }
        if (restore) return (WriteResult.Stuck, output);
        for (int i = 1; i <= Tries; i++)
        {
            say(Loc.T($"Restoring the original firmware ({i} of {Tries})…", $"Restaurando o firmware original ({i} de {Tries})…")); await pause();
            (int exit, output) = await run($"restore-{device} --yes --lang en");
            if (exit == 0 || WroteAndVerified(output)) return (WriteResult.RolledBack, output);
        }
        return (WriteResult.Stuck, output);
    }

    static readonly Regex Step = new(@"(read 1/2|read 2/2|writing)\s+(\d+) %", RegexOptions.Compiled);

    /// <summary>Progress from 0 to 100. A dry run only has the two reads.</summary>
    public static double Progress(string output, bool dryRun)
    {
        var m = Step.Matches(output);
        if (m.Count == 0) return 0;
        double p = double.Parse(m[^1].Groups[2].Value, CultureInfo.InvariantCulture) / 100;
        double each = dryRun ? 47 : 35;
        return m[^1].Groups[1].Value switch { "read 1/2" => p * each, "read 2/2" => each + p * each, _ => 70 + p * 30 };
    }

    /// <summary>Explains, in plain words, why the tool refused. The keys are pieces of its English output.</summary>
    public static string Explain(string output)
    {
        (string, string)[] known =
        [
            ("Download failed", Loc.T("Could not download the official 8BitDo firmware. Check your internet connection and try again.", "Não foi possível baixar o firmware oficial da 8BitDo. Verifique a internet e tente de novo.")),
            ("no longer lists version 1.09", Loc.T("The 8BitDo server no longer offers version 1.09.", "O servidor da 8BitDo não oferece mais a versão 1.09.")),
            ("not the expected official 1.09", Loc.T("The downloaded file is not the expected official firmware, so it was not used.", "O arquivo baixado não é o firmware oficial esperado, então não foi usado.")),
            ("newer than 1.09", Loc.T("The controller firmware is newer than 1.09, and the patch was not made for it.", "O firmware do controle é mais novo que o 1.09, e o patch não foi feito para ele.")),
            ("Only the factory firmware 1.00", Loc.T("The dongle firmware is not the factory 1.00, and the patch was not made for it.", "O firmware do dongle não é o 1.00 de fábrica, e o patch não foi feito para ele.")),
            ("not the one the patch was made for", Loc.T("The dongle contents differ from the factory firmware 1.00.", "O conteúdo do dongle é diferente do firmware 1.00 de fábrica.")),
            ("Could not build the patched firmware", Loc.T("The modified firmware did not pass the check.", "O firmware modificado não passou na verificação.")),
            ("update is pending", Loc.T("The device has a pending update.", "Há uma atualização pendente no aparelho.")),
            ("two reads differ", Loc.T("The two backup reads do not match. Try another cable or another USB port.", "As duas leituras do backup não são iguais. Tente outro cabo ou outra porta USB.")),
            ("Reading stopped", Loc.T("Reading the backup was interrupted. Try another cable or another USB port.", "A leitura do backup foi interrompida. Tente outro cabo ou outra porta USB.")),
            ("only one 8BitDo", Loc.T("Connect only one 8BitDo controller and one dongle.", "Conecte apenas um controle e um dongle 8BitDo.")),
            ("did not enter update mode", Loc.T("The device did not enter update mode. Unplug it, plug it back in and try again.", "O aparelho não entrou no modo de atualização. Desconecte, conecte de novo e repita.")),
            ("does not match its backup", Loc.T("The device does not match the backup.", "O aparelho não corresponde ao backup.")),
            ("Nothing found", Loc.T("The device was not found.", "O aparelho não foi encontrado.")),
            ("Cannot open", Loc.T("Windows did not allow opening the device. Close Steam and the 8BitDo software and try again.", "O Windows não deixou abrir o aparelho. Feche a Steam e o programa da 8BitDo e tente de novo.")),
        ];
        foreach (var (key, text) in known) if (output.Contains(key)) return text;
        return Loc.T("The tool stopped before finishing. See the log for details.", "A ferramenta parou antes de concluir. Veja o registro para mais detalhes.");
    }
}
