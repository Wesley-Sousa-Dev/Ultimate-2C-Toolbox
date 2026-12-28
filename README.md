> **Se quiser ver a versão em português do Brasil, [clique aqui](docs/pt-BR/README.md).**

# Ultimate 2C Toolbox

[![License: MIT](https://img.shields.io/badge/license-MIT-1477cc)](LICENSE)
[![Platform: Windows 10 and 11](https://img.shields.io/badge/platform-Windows%2010%20%7C%2011-1b2838)](#requirements)
[![.NET 10](https://img.shields.io/badge/.NET-10-512bd4)](#build-from-source)
[![Languages: English and Portuguese](https://img.shields.io/badge/languages-English%20%7C%20Portugu%C3%AAs-2a475e)](docs/pt-BR/README.md)
[![Battery patch by Ghermin](https://img.shields.io/badge/battery%20patch-by%20Ghermin-1c8a4b)](https://github.com/Ghermin/8bitdo-2c-battery-patch)
[![Unofficial project](https://img.shields.io/badge/project-unofficial-b97a00)](#warranty-and-risk)

See the battery level of your **Ultimate 2C Wireless** controller, made by 8BitDo, on Windows, in short notifications that also work while you play. The controller does not report its battery over the 2.4 GHz dongle; with the patch made by [Ghermin](https://github.com/Ghermin/8bitdo-2c-battery-patch), it does.

The first tool here is **Ultimate 2C Battery**, described on this page. More tools for the controller may come later, with no planned date.

[![Watch the video: how to install Ultimate 2C Battery](docs/media/preview.en.png)](docs/media/how-to-install.en.mp4)

**[Watch the video in English](docs/media/how-to-install.en.mp4)**: installation, notifications, L4 and R4, and themes (2 min 40 s, with music and on-screen text).

> [!IMPORTANT]
> **This is an unofficial project, with no connection to 8BitDo.** The app and the patch are not made, authorized, sponsored or supported by the company. Its name appears here only to identify the compatible controller.

> [!CAUTION]
> **This process can void your warranty.** It writes unofficial firmware to your controller and to your dongle. Only continue if you understand and accept that. Read [Warranty and risk](#warranty-and-risk) first.

## Contents

- [What it does](#what-it-does)
- [Requirements](#requirements)
- [Warranty and risk](#warranty-and-risk)
- [Option 1: install with the exe](#option-1-install-with-the-exe)
- [Option 2: clone and let your AI agent do it](#option-2-clone-and-let-your-ai-agent-do-it)
- [Using the app](#using-the-app)
- [L4 and R4](#l4-and-r4)
- [How it works](#how-it-works)
- [Firmware versions and SHA-256](#firmware-versions-and-sha-256)
- [Going back to the original firmware](#going-back-to-the-original-firmware)
- [Known limits](#known-limits)
- [Build from source](#build-from-source)
- [Credits](#credits)
- [License and removal requests](#license-and-removal-requests)
- [Thank you](#thank-you)

## What it does

![Battery notifications: connected, 25%, 10% and charging](docs/media/notifications.en.png)

| Moment | Notification |
|---|---|
| The controller connects | `Connected · 82%` |
| The battery drops to 50% | Blue |
| The battery drops to 25% and 15% | Yellow |
| The battery drops to 10% and 5% | Red |
| The USB cable is plugged in | `Charging` (there is no reliable percentage over the cable) |
| The controller turns off | `Disconnected`, with the last level read |
| The Steam menu is open in a game, on the desktop or in Big Picture | The battery stays on screen until you close the menu |

It works over 2.4 GHz (with the patch) and over Bluetooth (without any patch, because Windows already knows the level). The app does not inject anything into games or into Steam, and does not run as administrator.

## Requirements

- Windows 10 or 11, 64-bit.
- An **8BitDo Ultimate 2C Wireless** (USB ID `2DC8:310A`) and the 2.4 GHz dongle that came with it.
- Controller firmware **1.09 or older**, and dongle firmware **1.00**. Anything else is refused and nothing is written.
- A USB **data** cable. Some cables only charge.
- Internet access, to download the official firmware from 8BitDo.

## Warranty and risk

- **You can lose your warranty.** The 8BitDo manual states that unauthorized modifications void it.
- This project and the patch are **unofficial**. Do not ask 8BitDo for support for them.
- Writing firmware always carries a risk. The worst case is a power cut or a loose cable while writing.
- The patch was tested on few units. Yours should behave the same, but there is no guarantee.
- You use it at your own risk. The software is provided "as is", as the [license](LICENSE) says.

**If you are not fully aware of this, or do not agree with it, do not install the patch.** You can still install only the notifications and use the controller over Bluetooth.

What the process does to protect you:

- A full backup of each device comes first. It is read twice and compared.
- A complete dry run comes before the real thing, and writes nothing.
- Each device is written only after you allow it, one at a time.
- SHA-256 checks stop the process if the firmware is not exactly the expected one.
- Everything written is read back and compared. If a write fails, the wizard tries again, and then restores the official firmware.

## Option 1: install with the exe

For those who just want to click and play.

1. Download `Ultimate2CBattery-Setup.exe` from the [latest release](../../releases/latest).
2. Plug the **dongle** into the PC and connect the **controller to the same PC with a USB data cable**. Leave both connected until the end.
3. Open the file. If Windows shows a blue screen, click **More info** and then **Run anyway**. It appears because the file has no digital signature.
4. Follow the wizard: it identifies both devices, makes the backups, and asks for your permission before writing the controller and again before writing the dongle.
5. Unplug the cable, set the switch on the back of the controller to **2.4G**, and press **Home**. The battery level appears in the corner of the screen.

It takes about 5 minutes. **Do not unplug anything and do not turn off the PC while it is writing.** The wizard needs nothing else installed, and the app starts with Windows from then on (you can turn that off).

## Option 2: clone and let your AI agent do it

For those who prefer an AI agent (Claude Code, Codex, Cursor and others) to check everything on their machine before touching the firmware.

```powershell
git clone https://github.com/Wesley-Sousa-Dev/Ultimate-2C-Toolbox.git
cd Ultimate-2C-Toolbox
```

Open the folder in your agent and paste this:

```text
Read AGENTS.md completely and follow it to install the battery patch on my 8BitDo Ultimate 2C Wireless.
Check compatibility first, make the backups and run the dry runs.
Explain the risks and wait for my explicit YES before writing the controller, and again before writing the dongle.
If anything does not match AGENTS.md, stop and explain it to me.
```

[AGENTS.md](AGENTS.md) contains the safety rules, the exact commands, the expected answers and what to do if something fails. The agent must never write firmware without your explicit confirmation, one for each device.

## Using the app

The app lives in the tray, next to the clock. Right-click its icon to:

- show the battery or test the notification;
- set up L4 and R4;
- [customize the interface](#themes): colors, images, position and size;
- turn on or off the battery in the Steam menu and the start with Windows.

The controller must be in **X-input** mode (hold X + Home while turning it on) for the level to appear over 2.4 GHz.

In exclusive fullscreen games the notification may not appear. Use borderless windowed mode.

## Themes

In the tray menu, open **Customize interface**. Everything you change shows up right away, and nothing is saved until you click **Save and use**.

- **Colors:** any color, by code, on the color square or with an eyedropper that picks it from anything on the screen. Each situation has its own: connected, charging, fully charged, low battery and so on.
- **Three images:** background, middle and front, each with its own transparency, frosted effect, vividness, size and position. Use PNG with a transparent background in the ones on top. **Animated GIF, WebP and SVG** work too.
- **One look or many:** use the same look for every notification or give some of them their own.
- **App:** the window that sets up L4 and R4 has its own colors, images, transparency and corners, and the tray menu has its own colors.
- **Test on screen:** keeps the notification you are editing on screen until you click **Remove from screen**.

The app comes with four themes: Steam, Ocean, Red Night and Hot Pink. Changing one of them creates a copy, so the original is always there.

To share a theme, use **Export** and **Import**. The exported file is a `.zip` with:

```text
theme.json     colors, transparency of each image and which layer it goes on
assets/        the images
```

Your themes are in `%LOCALAPPDATA%\Ultimate2CBattery\themes`, in that same format, and uninstalling the app does not delete them. Only share images that you have the right to share.

> [!WARNING]
> **Be careful with themes from the internet.** Only use themes from people and sites you trust. A theme is always a `.zip` that you open in the app, with **Import**. If it comes as a program (`.exe`, `.msi`, `.bat`) or asks you to install something, do not open it. If the app refuses a theme, do not unpack it to try another way.

The app checks every theme before importing it, and shows what it found:

- **Zip bombs:** files that unpack to far more than a theme needs are refused, by what is really read and not by the size they declare. There are also limits of files, pixels, frames and memory.
- **Programs:** a theme only has `theme.json` and images. If there is anything else inside, a password or a path that leaves the folder, the whole theme is refused. The type of an image comes from its content, not from its name.
- **SVG:** it can carry programs and access the internet, so a theme with an SVG inside is refused. When you add your own SVG, it is cleaned, drawn in an isolated browser with programs and network turned off, and only the resulting images go into the theme. The app tells you if it had to remove something. Animations made with scripts do not move.

These checks lower the risk, but no check replaces being careful about where a file comes from.

## L4 and R4

**For now, the mapping of L4 and R4 is not done by software.** It is done on the controller itself, with its own buttons, and is stored there. The app shows the steps and then tests whether the right button reached the PC.

We are studying how to do this directly from the app, along with other conveniences. **There is no planned date yet.**

## How it works

The installation:

```mermaid
flowchart TD
    A[Connect the dongle and the controller by cable] --> B{Compatible versions?}
    B -- No --> X[Stop: nothing is written]
    B -- Yes --> C[Backup, read twice and compared]
    C --> D[Dry run, without writing]
    D --> E{Do you allow writing the controller?}
    E -- No --> X
    E -- Yes --> F[Write, read back and compare]
    F --> G{Do you allow writing the dongle?}
    G -- No --> Y[Stop: the controller works, without the level over 2.4 GHz]
    G -- Yes --> H[Write, read back and compare]
    H --> I[Install the notification app]
    F -. failed .-> R[Try again, then restore the official firmware]
    H -. failed .-> R
```

The path of the battery level, after the patch:

```mermaid
flowchart LR
    P[Controller<br>1.09 + patch] -- 2.4 GHz --> D[Dongle<br>1.00 + patch]
    D -- USB --> W[Notification app]
    P -- Bluetooth --> O[Windows] --> W
    S[Steam logs] -- menu open or closed --> W
    W --> N[Notification on the screen]
```

Where the wizard gets the patch tool and the firmware:

```mermaid
flowchart LR
    I[Wizard] --> G{Ghermin's GitHub<br>available?}
    G -- Yes --> V{SHA-256<br>as expected?}
    G -- No --> K[Safety copy in this project]
    V -- No --> K
    V -- Yes --> T[Patch tool v1.0.0]
    K --> T
    T --> B[Official 1.09 firmware<br>downloaded from 8BitDo and checked]
```

The wizard always tries Ghermin's repository first. The safety copy exists in case it is offline or no longer exists. Both are the same file, checked by the same SHA-256. The technical details of the patch are in [the original documentation](third_party/8bitdo-2c-battery-patch/source/docs/how-it-works.md).

## Firmware versions and SHA-256

SHA-256 is a fingerprint of a file: if a single byte changes, the fingerprint changes. The patch changes 9 bytes on the controller and 34 on the dongle, so **the patched firmware no longer has the same SHA-256 as the official one**. That is expected.

| Firmware area | SHA-256 |
|---|---|
| Controller, official 1.09 (file contents) | `dfd443c77f831008aa453ee2c1c9cb6871c36f8947c548e61d4387fba0a9da70` |
| Controller, 1.09 with the patch | `01b2f36c92799c381b6b1c7ddb7d3f4f48813d43500f8fa993bfd4586c19bfe2` |
| Dongle, factory 1.00 | `311768ba6c29453bf7ecc8bfb9b9f3d6810d65cd9f0992ff1d201566b441a792` |
| Dongle, 1.00 with the patch | `e106d8b50c5541bca0e9f00d76b2db00f520a99b3ef56af15af318381772deb4` |

What this means in practice:

- **The patch only works on these exact versions.** It edits bytes at fixed addresses, and those addresses can change in any other version. If 8BitDo releases a newer firmware, the tool refuses it.
- **Supporting another version requires reviewing the source code.** Someone has to analyze the new firmware, find the new addresses, and update the edits and the SHA-256 values in [`Firmware.cs`](third_party/8bitdo-2c-battery-patch/source/src/Firmware.cs). Changing only the SHA-256 to skip the check can break your device.
- **Other firmware modifications do not combine with this one.** On the dongle, any content other than the factory 1.00 is refused. On the controller, the whole firmware area is replaced by the official 1.09 with the patch, so another modification is lost. Tools made for the original firmware may also refuse or overwrite the patched one.
- **Updating with 8BitDo's software removes the patch.** The controller keeps working, but the level disappears over 2.4 GHz.

## Going back to the original firmware

Open `Ultimate2CBattery-Setup.exe`, choose **Restore original firmware**, and follow the wizard, with the controller on the cable and the dongle plugged in.

- The controller goes back to the official **1.09**, even if it had an older version before.
- The dongle goes back to the factory **1.00**.

The backups are in `%LOCALAPPDATA%\Ultimate2CBattery-Firmware\backups`. **Do not share them**: they contain the Bluetooth address, the pairings and the serial number of your devices.

To remove only the app, use **Installed apps** in Windows. That does not change the firmware.

## Known limits

- The patch and the app were tested on one set of controller and dongle, on Windows 11.
- The patch tool was tested on real devices. The wizard uses that same tool, but its automatic retry and restore were only tested in simulation.
- The Steam menu is detected through the logs that Steam writes. It is not an official interface, so a Steam update may break it.
- The official 1.09 firmware is not included here, because it belongs to 8BitDo. If 8BitDo's server stops offering it, the controller can only be patched or restored with your own copy of the official `.dat` file, placed in `%LOCALAPPDATA%\Ultimate2CBattery-Firmware`.
- The percentage is estimated by the controller from the battery voltage. Right after charging, it may fall a few points quickly.

## Build from source

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download) on Windows.

```powershell
powershell -ExecutionPolicy Bypass -File scripts\build.ps1
```

The script runs the tests and creates the app and the wizard in `artifacts`. To see the wizard screens without touching any device, run it with `--demo=ok`, `--demo=fail` or `--demo=incompatible`.

| Folder | Contents |
|---|---|
| [`src/Ultimate2CBattery`](src/Ultimate2CBattery) | The notification app and the setup wizard (C#, WPF) |
| [`tests`](tests) | Automated tests |
| [`third_party`](third_party/8bitdo-2c-battery-patch) | Ghermin's patch: safety copy of the program, source code and license |
| [`scripts`](scripts) | Build and uninstall |
| [`video`](video) | Source code of the 3D video |
| [`docs`](docs) | Portuguese version of this page, images and videos |

## Credits

**The battery patch was created by [Ghermin](https://github.com/Ghermin).** Without that work, this project would not exist: Ghermin found out how the firmware works, wrote the patch, and made the tool that writes it safely.

**Please visit [Ghermin/8bitdo-2c-battery-patch](https://github.com/Ghermin/8bitdo-2c-battery-patch) and give it a star.** It takes a second and recognizes the person who solved the hard part.

The update flow used by the tool comes from [arithon-f/8bitdo-ultimate-2c-toolkit](https://github.com/arithon-f/8bitdo-ultimate-2c-toolkit), as Ghermin credits.

This repository adds the notification app, the setup wizard, the L4 and R4 assistant, and the documentation.

## License and removal requests

This project is **non-profit**. It is free, and it was made to help other players.

- The code of this repository is under the [MIT license](LICENSE).
- The patch by Ghermin is also under the MIT license. Its [license and copyright notice](third_party/8bitdo-2c-battery-patch/LICENSE) are kept in the repository and inside the wizard. The other components are listed in [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).
- **If the original author of the patch asks for it to be removed from this project, it will be removed.** An issue in this repository is enough.
- 8BitDo, Ultimate 2C, Steam and Windows are trademarks or product names of their owners. They are used here only to describe compatibility. This project does not use their logos and is not affiliated with, or endorsed by, any of them.

## Thank you

If this project helped you, a star is very welcome, and thank you to everyone who leaves one. But [give one to Ghermin](https://github.com/Ghermin/8bitdo-2c-battery-patch) first.

Have fun, and may your battery never run out in the middle of a boss fight.
