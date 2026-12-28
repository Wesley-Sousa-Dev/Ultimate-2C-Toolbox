using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Ultimate2CBattery;

/// <summary>
/// The pages, in order: Welcome → Connect → Check (backup and dry run) → Consent → Write, once per device → Install.
/// Nothing is written to a device without its own Consent page.
/// </summary>
public sealed partial class SetupWindow
{
    readonly PatchToolSource patchSource = new();
    /// <summary>Kept for the whole session, so going back and forth does not download it again.</summary>
    Task<PatchTool>? patchTool;
    PatchToolStatus found = PatchToolStatus.Parse("");
    bool restoring;

    static string StepController => Loc.T("Step 3 of 5 · Controller", "Passo 3 de 5 · Controle");
    static string StepDongle => Loc.T("Step 4 of 5 · Dongle", "Passo 4 de 5 · Dongle");
    static string StepRestore => Loc.T("Restore", "Restaurar");
    static string StepRecover => Loc.T("Recovery", "Recuperação");
    static string Firmware(double? version) => version?.ToString("0.00", CultureInfo.InvariantCulture) ?? Loc.T("not read", "não lido");

    /// <summary>The demo shows no real path, so its screenshots can be shared.</summary>
    string BackupsFolder => demo ? @"%LOCALAPPDATA%\Ultimate2CBattery-Firmware\backups" : Installation.Backups;

    void Welcome()
    {
        restoring = false;
        Page(Loc.T("Welcome", "Bem-vindo"), Loc.T("Ultimate 2C Wireless battery on Windows", "Bateria do Ultimate 2C Wireless no Windows"));
        Say(Loc.T("This wizard will:", "Este assistente vai:"));
        Say(Loc.T(
            "1.  Identify your controller and dongle\n2.  Back up both\n3.  Update the controller to firmware 1.09 with the battery patch\n4.  Patch the dongle\n5.  Install the notification app, which starts with Windows",
            "1.  Identificar seu controle e seu dongle\n2.  Fazer backup dos dois\n3.  Atualizar o controle para o firmware 1.09 com o patch de bateria\n4.  Aplicar o patch no dongle\n5.  Instalar o programa de avisos, que abre junto com o Windows"));
        Say(Loc.T("Nothing is written to the controller or the dongle without your permission, one at a time.", "Nada é gravado no controle ou no dongle sem você permitir, um de cada vez."), Theme.Blue);
        Say(Loc.T("Writing this unofficial firmware can void the warranty. Only continue if you accept that.", "Gravar este firmware não oficial pode anular a garantia. Só continue se estiver ciente disso."), Theme.Yellow);
        Say(Loc.T("Unofficial project, not affiliated with or endorsed by 8BitDo.", "Projeto não oficial, sem vínculo com a 8BitDo e sem apoio dela."), null, 15);
        Say(Loc.T("You need internet access and a USB data cable.\nBattery patch by Ghermin (MIT)", "Precisa de internet e de um cabo USB de dados.\nPatch de bateria por Ghermin (MIT)"), Theme.Muted, 14);
        Foot(Loc.T("Restore original firmware", "Restaurar firmware original"), () => { restoring = true; Connect(); });
        Foot(Loc.T("Next", "Avançar"), Connect, true);
    }

    async void Connect()
    {
        int me = Page(Loc.T("Step 1 of 5 · Connect", "Passo 1 de 5 · Conectar"), Loc.T("Connect the controller and the dongle", "Conecte o controle e o dongle"));
        Say(Loc.T(
            "1.  Plug the dongle into the PC.\n2.  Connect the controller to the same PC with a USB data cable.\n3.  Leave both connected until the end.",
            "1.  Plugue o dongle no PC.\n2.  Ligue o controle ao mesmo PC com um cabo USB de dados.\n3.  Deixe os dois conectados até o fim."));
        string controllerName = Loc.T("Controller", "Controle"), searching = Loc.T("searching…", "procurando…");
        var controller = Say($"{controllerName}: {searching}", Theme.Muted, 18);
        var dongle = Say($"Dongle: {searching}", Theme.Muted, 18);
        var note = Say("", Theme.Yellow, 15);
        var credit = Say(Loc.T("Getting the battery patch…", "Obtendo o patch de bateria…"), Theme.Muted, 13);
        Foot(Loc.T("Back", "Voltar"), Welcome);
        var next = Foot(Loc.T("Next", "Avançar"), () => { if (restoring) ConsentRestore(); else if (found.PadPatched && found.DonglePatched) Install(); else Check(); }, true);
        next.IsEnabled = false;
        Button? only = null;

        try
        {
            var patch = await PreparePatchTool(() => page == me);
            if (patch == null) return;
            credit.Text = patch.Credit;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            if (page != me) return;
            credit.Text = "";
            note.Text = e is InvalidDataException ? e.Message
                : Loc.T("Could not prepare the tool: ", "Não foi possível preparar a ferramenta: ") + e.Message + Loc.T("\nYour antivirus may have blocked it.", "\nO antivírus pode tê-la bloqueado.");
            return;
        }

        while (page == me)
        {
            var (_, output) = await run("status --lang en", null);
            if (page != me) return;
            found = PatchToolStatus.Parse(output);
            // 2DC8:3208 is a device left in update mode by an interrupted write.
            if (!demo && NativeMethods.HidPaths().Any(p => p.Contains("vid_2dc8&pid_3208", StringComparison.OrdinalIgnoreCase))) { Recover(); return; }

            void Show(TextBlock t, string name, int count, double? version, bool patched, bool ok)
            {
                t.Text = count == 0 ? $"{name}: {searching}" : count > 1 ? $"{name}: {Loc.T("more than one connected", "mais de um conectado")}"
                    : $"{(ok ? "✔" : "✖")}  {name}: firmware {Firmware(version)}, {(patched ? Loc.T("already patched", "já com o patch") : ok ? Loc.T("compatible", "compatível") : Loc.T("not compatible", "não compatível"))}";
                t.Foreground = count == 0 ? Theme.Muted : ok ? Theme.Green : Theme.Yellow;
            }
            Show(controller, controllerName, found.Pads, found.Pad, found.PadPatched, found.PadOk);
            Show(dongle, "Dongle", found.Dongles, found.Dongle, found.DonglePatched, found.DongleOk);

            bool wrong = found is { Pads: 1, PadOk: false } or { Dongles: 1, DongleOk: false };
            next.IsEnabled = found.Ready && (!restoring || found.PadPatched || found.DonglePatched);
            note.Text =
                found.Pads > 1 || found.Dongles > 1 ? Loc.T("Leave only one controller and one dongle connected.", "Deixe só um controle e um dongle conectados.")
                : wrong ? Loc.T("This firmware version is not compatible with the patch, so nothing will be written. You can still install the notifications: over Bluetooth the percentage works without the patch.",
                    "Esta versão de firmware não é compatível com o patch, então nada será gravado. Você ainda pode instalar os avisos: em Bluetooth a porcentagem funciona sem patch.")
                : restoring && found.Ready && !next.IsEnabled ? Loc.T("Neither one has the patch: there is nothing to restore.", "Nenhum dos dois tem o patch: não há o que restaurar.")
                : found.Wireless ? Loc.T("The controller is connected wirelessly. Plug the USB cable into it.", "O controle está ligado sem fio. Conecte o cabo USB nele.")
                : found is { Pads: 0, Dongles: 1 } ? Loc.T("If the controller is already on the cable and does not show up, the cable may be charge-only: try another one.", "Se o controle já está no cabo e não aparece, o cabo pode ser só de carga: tente outro.")
                : "";
            if (wrong && only == null)
            {
                footer.Children.Insert(1, only = FlatButton.Create(OnlyAppText, InstallOnly));
                only.Margin = new(12, 12, 0, 0);
            }
            await Task.Delay(1500);
        }
    }

    /// <summary>Downloads (or unpacks) the patch tool and saves it. Null if the page was left in the meantime.</summary>
    async Task<PatchTool?> PreparePatchTool(Func<bool> stillHere)
    {
        if (demo) { await Task.Delay(300); return stillHere() ? new PatchTool([], scenario == "ok" ? PatchToolOrigin.GitHub : PatchToolOrigin.Bundled) : null; }
        await Task.Run(Installation.CloseApp);
        if (patchTool is null or { IsFaulted: true }) patchTool = patchSource.Get();
        var patch = await patchTool;
        if (!stillHere()) return null;
        await Task.Run(() => Installation.SavePatchTool(patch));
        return patch;
    }

    async void Check()
    {
        Page(Loc.T("Step 2 of 5 · Backup and check", "Passo 2 de 5 · Backup e verificação"), Loc.T("Backing up and testing", "Fazendo backup e testando"));
        Say(Loc.T("A full dry run checks everything and restarts the devices without writing anything. It takes about 2 minutes.", "Uma simulação completa confere tudo e reinicia os aparelhos sem gravar nada. Leva cerca de 2 minutos."));
        // One at a time: in update mode both show up with the same USB identifier.
        var (ok, output) = await Work(async (say, progress) =>
        {
            foreach (var (device, done) in new[] { ("controller", found.PadPatched), ("dongle", found.DonglePatched) })
            {
                if (done) continue;
                say(device == "dongle" ? Loc.T("Dongle: checking…", "Dongle: verificando…") : Loc.T("Controller: checking…", "Controle: verificando…"));
                var (exit, o) = await run($"patch-{device} --dry-run --lang en", progress);
                if (exit != 0) return (false, o);
                await Task.Delay(demo ? 100 : 3000);
            }
            return (true, "");
        }, true);
        if (!ok) { Failure(Loc.T("The check did not pass", "A verificação não passou"), FirmwareWriter.Explain(output) + Loc.T("\n\nNothing was written.", "\n\nNada foi gravado."), Connect); return; }
        Consent(!found.PadPatched);
    }

    void Consent(bool pad)
    {
        Page(pad ? StepController : StepDongle, pad ? Loc.T("Ready to update the controller?", "Podemos atualizar o controle?") : Loc.T("Ready to patch the dongle?", "Podemos aplicar o patch no dongle?"));
        Say(Loc.T("✔  Backup done and check passed. Nothing has been written to this device yet.", "✔  Backup feito e verificação aprovada. Nada foi gravado neste aparelho ainda."), Theme.Green);
        Say(pad
            ? Loc.T($"The controller goes from firmware {Firmware(found.Pad)} to 1.09 with the battery patch. Pairings and settings are kept.", $"O controle passa do firmware {Firmware(found.Pad)} para o 1.09 com o patch de bateria. Pareamentos e ajustes são mantidos.")
            : Loc.T("The dongle stays on firmware 1.00, with the battery patch. The pairing is kept.", "O dongle continua no firmware 1.00, com o patch de bateria. O pareamento é mantido."));
        Say(Loc.T("Before you allow it, know that:", "Antes de permitir, saiba que:"), Theme.Blue);
        Say(Loc.T(
                "•  The patch is unofficial, was tested on few devices and can void the warranty.\n•  The biggest risk is the cable coming loose or the power going out while writing.\n•  If writing fails, the wizard tries again and then restores the official firmware by itself.",
                "•  O patch não é oficial, foi testado em poucos aparelhos e pode anular a garantia.\n•  O maior risco é o cabo soltar ou faltar energia durante a gravação.\n•  Se a gravação falhar, o assistente tenta de novo e depois restaura o firmware oficial sozinho.")
            + (pad ? Loc.T("\n•  Restoring takes the controller to the official 1.09, not to an older version.", "\n•  A restauração leva o controle para o 1.09 oficial, não para uma versão mais antiga.") : ""), null, 15);

        var power = System.Windows.Forms.SystemInformation.PowerStatus;
        bool onBattery = power.PowerLineStatus == System.Windows.Forms.PowerLineStatus.Offline;
        if (onBattery) Say(Loc.T("This laptop is running on battery. Plug in the charger before you continue.", "O notebook está na bateria. Ligue o carregador antes de continuar."), Theme.Yellow);

        Foot(CancelText, () => Failure(Loc.T("Setup stopped", "Instalação interrompida"), pad
            ? Loc.T("Nothing was written to the controller or the dongle.", "Nada foi gravado no controle nem no dongle.")
            : Loc.T("Nothing was written to the dongle. The controller works normally, but the percentage over 2.4 GHz only shows up with the patch on both.", "Nada foi gravado no dongle. O controle funciona normalmente, mas a porcentagem em 2.4 GHz só aparece com o patch nos dois."), Connect));
        var go = Foot(pad ? Loc.T("Allow and write to controller", "Permitir e gravar no controle") : Loc.T("Allow and write to dongle", "Permitir e gravar no dongle"), () => Write(pad, false), true);
        if (onBattery && power.BatteryLifePercent < 0.3) go.IsEnabled = false;
    }

    void ConsentRestore()
    {
        Page(StepRestore, Loc.T("Go back to the original firmware?", "Voltar ao firmware original?"));
        Say(Loc.T("The controller goes back to the official 1.09 and the dongle to the factory 1.00. The percentage over 2.4 GHz stops showing up. Pairings and settings are kept.",
            "O controle volta para o 1.09 oficial e o dongle para o 1.00 de fábrica. A porcentagem em 2.4 GHz deixa de aparecer. Pareamentos e ajustes são mantidos."));
        Say(Loc.T("A new backup is made first. The biggest risk is the cable coming loose or the power going out while writing.", "Um novo backup é feito antes. O maior risco é o cabo soltar ou faltar energia durante a gravação."), Theme.Yellow, 15);
        Foot(CancelText, Welcome);
        Foot(Loc.T("Allow and restore both", "Permitir e restaurar os dois"), () => Write(found.PadPatched, true), true);
    }

    async void Write(bool pad, bool restore)
    {
        string name = pad ? Loc.T("controller", "controle") : "dongle";
        Page(restore ? StepRestore : pad ? StepController : StepDongle, Loc.T($"Writing to the {name}", $"Gravando no {name}"));
        var (result, output) = await Work((say, progress) => FirmwareWriter.Write(pad ? "controller" : "dongle", restore, a => run(a, progress), say, () => Task.Delay(demo ? 400 : 4000)), false);
        switch (result)
        {
            case WriteResult.Done:
                await Task.Delay(demo ? 100 : 3000);
                if (pad && restore && found.DonglePatched) Write(false, true);
                else if (restore) Restored();
                else if (pad && !found.DonglePatched) Consent(false);
                else Install();
                break;
            case WriteResult.NotWritten:
                Failure(Loc.T($"The {name} was not written", $"O {name} não foi gravado"), FirmwareWriter.Explain(output) + Loc.T($"\n\nNothing was changed on the {name}.", $"\n\nNada foi alterado no {name}."), Connect);
                break;
            case WriteResult.RolledBack:
                Failure(Loc.T($"The {name} is back on the official firmware", $"O {name} voltou ao firmware oficial"), Loc.T(
                    $"Writing the patch failed {FirmwareWriter.Tries} times, and the wizard restored the {name} automatically. It should work normally, without the percentage over 2.4 GHz.\n\nBefore trying again, change the cable or the USB port.",
                    $"A gravação do patch falhou {FirmwareWriter.Tries} vezes, e o assistente restaurou o {name} automaticamente. Ele deve funcionar normalmente, sem a porcentagem em 2.4 GHz.\n\nAntes de tentar de novo, troque o cabo ou a porta USB."), Connect);
                break;
            default:
                Page(Loc.T("Attention", "Atenção"), Loc.T($"The {name} needs one more try", $"O {name} precisa de mais uma tentativa"));
                Say(Loc.T("Writing and restoring failed. The device should be in update mode, where it can still be written.", "A gravação e a restauração falharam. O aparelho deve estar em modo de atualização, em que ainda é possível gravar."), Theme.Yellow);
                Say(pad
                    ? Loc.T("1.  Change the cable or the USB port.\n2.  If the controller does not respond, turn it off, hold L1 + R1 and plug in the cable.\n3.  Click Try again.", "1.  Troque o cabo ou a porta USB.\n2.  Se o controle não responder, desligue-o, segure L1 + R1 e conecte o cabo.\n3.  Clique em Tentar de novo.")
                    : Loc.T("1.  Leave the dongle plugged in. If you need to change the USB port, do it now.\n2.  Click Try again.", "1.  Deixe o dongle plugado. Se precisar trocar a porta USB, faça isso agora.\n2.  Clique em Tentar de novo."));
                Say(Loc.T("The backups are in:\n", "Os backups estão em:\n") + BackupsFolder, Theme.Muted, 14);
                Foot(RetryText, () => Write(pad, restore), true);
                break;
        }
    }

    /// <summary>An earlier write stopped halfway (the PC was turned off, for example) and left the device in update mode.</summary>
    void Recover()
    {
        Page(StepRecover, Loc.T("A device is in update mode", "Um aparelho está em modo de atualização"));
        Say(Loc.T("An earlier write did not finish. The wizard can write the official firmware again: 1.09 on the controller or the factory 1.00 on the dongle.", "Uma gravação anterior não terminou. O assistente pode gravar de novo o firmware oficial: 1.09 no controle ou 1.00 de fábrica no dongle."));
        Say(Loc.T("Leave only the device with the problem connected. The dongle is recovered with the backup made on this PC.", "Deixe conectado só o aparelho com problema. O dongle é recuperado com o backup feito neste PC."), Theme.Yellow, 15);
        Foot(Loc.T("Allow and recover", "Permitir e recuperar"), async () =>
        {
            Page(StepRecover, Loc.T("Recovering", "Recuperando"));
            var (result, output) = await Work(async (say, progress) =>
            {
                // The tool checks the identity: if this is not the controller it refuses without writing, and we try the dongle.
                var r = await FirmwareWriter.Write("controller", true, a => run(a, progress), say, () => Task.Delay(4000));
                return r.Result == WriteResult.NotWritten && r.Output.Contains("is not the controller")
                    ? await FirmwareWriter.Write("dongle", true, a => run(a, progress), say, () => Task.Delay(4000)) : r;
            }, false);
            if (result == WriteResult.Done) { restoring = false; Connect(); }
            else Failure(Loc.T("Not recovered yet", "Ainda não foi recuperado"), FirmwareWriter.Explain(output)
                + Loc.T("\n\nThe device is still in update mode. The backups are in:\n", "\n\nO aparelho continua em modo de atualização. Os backups estão em:\n") + BackupsFolder, Connect);
        }, true);
    }

    void Restored()
    {
        Page(Loc.T("Done", "Concluído"), Loc.T("Original firmware restored", "Firmware original restaurado"));
        Say(Loc.T("✔  The patch was removed. The notification app still works over Bluetooth; to remove it, use Installed apps in Windows.", "✔  O patch foi removido. O programa de avisos continua funcionando em Bluetooth; para removê-lo, use Aplicativos instalados, no Windows."), Theme.Green);
        Foot(Loc.T("Close", "Fechar"), Close, true);
    }

    void InstallOnly() { found = PatchToolStatus.Parse(""); Install(); }

    async void Install()
    {
        bool patched = found.Pads > 0;
        Page(Loc.T("Step 5 of 5 · App", "Passo 5 de 5 · Programa"), Loc.T("Installing the notification app", "Instalando o programa de avisos"));
        Say(Loc.T("Copying and setting it to start with Windows…", "Copiando e configurando para abrir com o Windows…"), Theme.Blue);
        try { if (demo) await Task.Delay(500); else { await Task.Run(Installation.Install); Installation.Launch(); } }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.ComponentModel.Win32Exception)
        {
            Failure(Loc.T("The app was not installed", "O programa não foi instalado"), e.Message
                + (patched ? Loc.T("\n\nThe controller and the dongle already have the patch; only the app is missing.", "\n\nO controle e o dongle já estão com o patch; falta só o programa.") : ""), Install);
            return;
        }
        Page(Loc.T("Done", "Concluído"), Loc.T("All set!", "Tudo pronto!"));
        Say(Loc.T("✔  App installed. It starts with Windows and stays next to the clock.", "✔  Programa instalado. Ele abre junto com o Windows e fica no ícone perto do relógio."), Theme.Green);
        if (patched)
        {
            Say(Loc.T("✔  Controller and dongle have the battery patch.", "✔  Controle e dongle com o patch de bateria."), Theme.Green);
            Say(Loc.T("Now unplug the cable, check that the switch on the back of the controller is set to 2.4G, and press Home. The battery shows up in the corner of the screen.", "Agora tire o cabo, confira se a chave atrás do controle está em 2.4G e aperte Home. A bateria aparece no canto da tela."));
            Say(Loc.T("Backups (do not share them, they contain data from your controller):\n", "Backups (não compartilhe, eles contêm dados do seu controle):\n") + BackupsFolder, Theme.Muted, 14);
            Say(Loc.T("Updating with the 8BitDo software removes the patch. To undo everything, open this installer and choose Restore original firmware.", "Atualizar pelo programa da 8BitDo remove o patch. Para desfazer tudo, abra este instalador e escolha Restaurar firmware original."), Theme.Muted, 14);
        }
        else Say(Loc.T("Without the patch, the percentage only shows up over Bluetooth. Over 2.4 GHz the app only notifies when the controller connects and disconnects.", "Sem o patch, a porcentagem aparece só em Bluetooth. Em 2.4 GHz o programa avisa apenas quando o controle conecta e desconecta."));
        Foot(Loc.T("Finish", "Concluir"), Close, true);
    }
}
