# Guide for AI agents

You are helping a person install an **unofficial battery patch** on their Ultimate 2C Wireless controller and on its 2.4 GHz dongle. This writes firmware to real hardware. A mistake can leave a device unusable, so follow this guide exactly.

If you were asked to change the code instead, go to [Working on the code](#working-on-the-code).

## Rules you must not break

1. **Never write firmware without the person's explicit confirmation.** Ask once for the controller and once more for the dongle. A general request such as "install everything" is not a confirmation. Ask right before each write, and wait for a clear YES.
2. **Never bypass a check** of model, version or SHA-256, and never edit the patch tool or the wizard to accept another firmware.
3. **If anything differs from this guide, stop and explain.** Do not improvise with firmware.
4. **Never interrupt a write.** Do not kill the process, set a short timeout, or let the PC sleep.
5. **Never publish, upload, commit or print the contents of the backups.** They contain the Bluetooth address, the pairings and the serial number.
6. Do not run anything as administrator. Do not inject code into games or into Steam.
7. Do not invent a battery value or a result. If something was not verified, say so.

## Before you start, tell the person

- This can **void the warranty**, and it is not supported by 8BitDo.
- The worst case is a power cut or a loose cable while writing.
- Restoring takes the controller to the official **1.09**, even if it had an older version before.
- Updating later with the official software removes the patch.

If the person does not agree, stop. You can still offer to install only the notifications, which show the percentage over Bluetooth.

## Step 1: prepare the tool

Use the patch tool by Ghermin, version 1.0.0. Work **outside the repository**, so that backups never end up in git.

```powershell
$dir = "$env:LOCALAPPDATA\Ultimate2CBattery-Firmware"
$tool = "$dir\8bitdo-2c-battery-patch.exe"
$sha = '9576ce56bf188496a0ccad3f26b5bb73edcb5407b8e84246e70ffe17dba9472b'
New-Item -ItemType Directory -Force $dir | Out-Null
try {
    Invoke-WebRequest -UseBasicParsing -TimeoutSec 30 -OutFile $tool 'https://github.com/Ghermin/8bitdo-2c-battery-patch/releases/download/v1.0.0/8bitdo-2c-battery-patch.exe'
} catch { Write-Host 'Download failed: using the safety copy.' }
if (-not (Test-Path $tool) -or (Get-FileHash $tool -Algorithm SHA256).Hash -ne $sha) {
    Copy-Item third_party\8bitdo-2c-battery-patch\8bitdo-2c-battery-patch.exe $tool -Force
}
if ((Get-FileHash $tool -Algorithm SHA256).Hash -ne $sha) { Remove-Item $tool; throw 'SHA-256 does not match: stop.' }
```

- The version is fixed on purpose. If a newer one exists, do not use it without reviewing its source code and asking the person.
- The source code is in `third_party/8bitdo-2c-battery-patch/source`. Read `src/Firmware.cs` and `src/Flasher.cs` if the person wants a review.

Always run the tool with `--lang en`, so that the output matches this guide.

## Step 2: connect and check compatibility (read-only)

Ask the person to:

1. close Steam, any 8BitDo software and Ultimate 2C Battery;
2. plug the dongle into the PC;
3. connect the controller to the same PC with a USB **data** cable;
4. leave both connected until the end.

```powershell
& $tool status --lang en
```

Expected, with your versions:

```text
Controller on the USB cable: firmware 1.06, not patched.
Dongle alone (controller off or on cable): firmware 1.00, not patched.
```

| Result | What to do |
|---|---|
| Controller 1.09 or older, dongle 1.00 | Compatible. Continue |
| "patched" on both | Nothing to write. Go to step 6 |
| "patched" on one | Only the other one needs the patch |
| Controller newer than 1.09, or dongle other than 1.00 | **Stop.** Not compatible |
| Controller not found | Try another cable (many only charge) or another port. Turn it on in X-input mode: hold X + Home |
| More than one controller or dongle | Ask the person to leave only one of each |

The USB ID must be `2DC8:310A` (controller) and `2DC8:301C` or `2DC8:310A` (dongle). `2DC8:3208` means that a device is in update mode: see [If something fails](#if-something-fails).

## Step 3: dry run (writes nothing)

One at a time, because both devices use the same USB ID in update mode. Each command makes a full backup, read twice, enters update mode, checks everything and restarts the device. It takes 1 to 3 minutes. Do not use a timeout shorter than 10 minutes.

```powershell
& $tool patch-controller --dry-run --lang en
& $tool patch-dongle --dry-run --lang en
```

Continue only if **both** end with exit code 0 and `Dry run: nothing was written.` Then:

- check that `$dir\backups` has one new file per device (512 KB for the controller, 128 KB for the dongle) and that they match the `SHA256SUMS` file in the same folder;
- suggest that the person keep a second copy of that folder in a private place.

Right after restarting, the controller may connect to the dongle for a second, and the tool may show the dongle's version. Wait a few seconds and run `status` again.

## Step 4: write the controller

Tell the person the current version, that it will become 1.09 with the patch, and the risks. Ask them not to touch anything. Then ask, in a message of its own:

> Can I write firmware 1.09 with the battery patch to your **controller** now? Answer YES to allow only the controller.

Only after the YES:

```powershell
& $tool patch-controller --yes --lang en
```

Success is exit code 0 and `Written and read back: OK.` Confirm with `status`: controller 1.09, patched.

## Step 5: write the dongle

Ask again, for the dongle only:

> Can I write the battery patch to your **dongle** now? Answer YES to allow the dongle.

Only after the YES:

```powershell
& $tool patch-dongle --yes --lang en
```

Success is exit code 0 and `Written and read back: OK.` Confirm with `status`: dongle 1.00, patched.

## Step 6: install the app and test

The simplest way is to download `Ultimate2CBattery-Setup.exe` from the releases of this repository. It detects that both devices are already patched and installs only the app.

To build it (requires the .NET 10 SDK):

```powershell
powershell -ExecutionPolicy Bypass -File scripts\build.ps1
```

Then ask the person to open `artifacts\setup\Ultimate2CBattery-Setup.exe`.

To test, ask the person to unplug the cable, set the switch on the back to **2.4G** and press **Home**. Wait a few seconds and run `status` again: the battery percentage must appear. The notification must show `Connected · NN%`.

## If something fails

- **It refused before writing:** nothing changed. Read the message, explain it and do not insist.
- **It failed while writing:** the device stays in update mode (`2DC8:3208`), where it can be written again. Keep it connected and run **the same command** again. The confirmation already given covers this retry. If it fails three times, ask the person to change the cable or the port, and then use the restore command below.
- **The controller does not respond:** turn it off, hold L1 + R1 and connect the cable. This enters update mode. Then run the same action again.
- **Download of the official firmware failed:** check the connection. The tool also accepts the person's own copy of the official 1.09 `.dat` file, placed next to it. It is checked by SHA-256 as well.

To go back to the original firmware, ask for confirmation for each device, exactly as in steps 4 and 5:

```powershell
& $tool restore-controller --yes --lang en
& $tool restore-dongle --yes --lang en
```

## At the end, report

- the versions before and after;
- which checks passed, and anything that was not tested;
- where the backups are, and that they must not be shared;
- that the patch was made by [Ghermin](https://github.com/Ghermin/8bitdo-2c-battery-patch), who deserves a star.

## Working on the code

| Folder | Contents |
|---|---|
| `src/Ultimate2CBattery` | Notification app and setup wizard (C#, .NET 10, WPF) |
| `tests` | Automated tests |
| `third_party` | Unmodified copy of Ghermin's patch. Do not edit it |
| `scripts` | Build and uninstall |
| `video` | Source code of the 3D video |

- Build and test with `scripts\build.ps1`. The tests must pass before any commit.
- To see the wizard without touching devices, use `--demo=ok`, `--demo=fail` or `--demo=incompatible`. Never run the wizard in any other way just to test it: it can write firmware.
- Every text on screen exists in English and in Brazilian Portuguese. `README.md` and `docs/pt-BR/README.md` must keep the same structure and content.
- Commits use [Conventional Commits](https://www.conventionalcommits.org), in English, in a single line.
- Never commit backups, logs, official firmware, or data from someone's devices.
