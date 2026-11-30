# Tanchjim Desk

A portable Windows app to control **TANCHJIM LUNA** and **SPACE** USB DACs: volume, gain, digital filter, DAC mode,
DRE optimization and channel balance. Its layout follows the DAC page of the official TANCHJIM phone app.
Free and open source (MIT), independent and unofficial.

![Tanchjim Desk with a LUNA AT](docs/screenshot.png)

## Supported devices

| Model | USB product name | Status |
| :--- | :--- | :--- |
| LUNA AT | `TANCHJIM-LUNA AT` (`2FC6:F0F0`) | Tested on real hardware: every read and write, connect and disconnect |
| LUNA | `TANCHJIM-LUNA` | Same command set as the LUNA AT; not yet tested on a real unit |
| SPACE | `TANCHJIM-SPACE` | Same command set; not yet tested on a real unit |

Like the official app, the model is recognised from the USB product name. Only the LUNA AT's product ID is trusted
when Windows does not report a name. Other devices on the same vendor ID are never opened or written to: SPACE II,
SPACE PRO and SPACE PRO AT (different command sets), and LETECIEL DACs.

## Features

- **Current volume** in the official app's 61 steps (mute to 0 dB), with ±0.5 dB fine adjustment.
- **Volume limit**: a software cap re-checked every second, so the DAC never stays above it.
- **Settings list** as in the phone app: sampling rate, gain (low 2 Vrms / high 4 Vrms), the five digital filters,
  DAC mode (Class AB / Class H, LUNA family) and lighting (SPACE). Click a row to choose an option.
- **DAC DRE optimization** switch (firmware 7 or later on LUNA, 9 or later on SPACE).
- **Channel balance** in 0.5 dB steps, up to ±20 dB.
- Every change is **read back from the DAC**: the app only shows what the device reports.
- **Notification area**: the icon's tooltip shows the volume. From the ⚙ menu you can keep the app running there when
  the window is closed, start it with Windows (it starts in the notification area) and turn on **Ctrl+Alt+↑/↓** to change
  the DAC volume by 1 dB from any app. All three are off by default.
- **Languages**: English, French, German, Italian, Portuguese (Brazil), Spanish, Simplified Chinese, Japanese.
  Follows Windows by default; change it from the globe button in the title bar, or start with `--lang=en|fr|de|it|pt|es|zh|ja`.
- **Simulation mode** to try the app without a DAC: `TanchjimDesk.exe --demo=luna-at|luna|space`.
  An in-memory DAC answers the same commands; nothing is sent to any hardware.
- **Portable**: a single `.exe`, no installer, no admin rights, no extra driver.

## Download and run

1. Download `TanchjimDesk.exe` from the [Releases](../../releases) page.
2. Plug in the DAC and run the exe. Windows SmartScreen may warn because the exe is not code-signed:
   choose *More info → Run anyway*, or build it yourself from source.

Requirements: Windows 10 or 11, 64-bit. The app talks to the DAC through the standard Windows HID driver:
it does not need, install or change any driver (the official Windows app's libusb filter driver is not required).

### With Scoop

This repository is also a [Scoop](https://scoop.sh) bucket (available from the first release):

```powershell
scoop bucket add tanchjim https://github.com/Max028/TanchjimDAC-DesktopAppPortable
scoop install tanchjim-desk
```

It adds a *Tanchjim Desk* Start menu shortcut, `scoop update tanchjim-desk` gets new releases,
and settings are kept across updates.

## Privacy

- No network access, no telemetry, no accounts, no update checks.
- *Start with Windows* adds a single per-user entry under
  `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`; turning the option off removes it.
- Settings are stored only on your PC, in a `TanchjimData` folder next to the exe
  (or in `%LOCALAPPDATA%\TanchjimDesk` if that folder is not writable). Delete it to reset the app.
- The app only reads and writes the DAC's vendor HID interface; it does not touch audio streams.

## Safety

- Start with a low volume, especially with **high gain** and sensitive IEMs. Use the volume limit.
- Only commands that the official app uses are sent. Commands that write to the DAC's flash memory are never sent,
  and neither is the LED command on models without a LED.
- Use at your own risk: see the warranty disclaimer in the [license](LICENSE).

## Build from source

Requires the [.NET 9 SDK](https://dotnet.microsoft.com/download) on Windows.

```bash
git clone https://github.com/Max028/TanchjimDAC-DesktopAppPortable.git tanchjim-desk
cd tanchjim-desk
dotnet publish TanchjimDesk -c Release -o dist
```

The result is a self-contained single file, `dist/TanchjimDesk.exe`.

Release builds are made by [GitHub Actions](.github/workflows/build.yml), not on a personal PC:
pushing a tag such as `v1.2.0` builds the exe from that tag's source, sets its version from the tag
and publishes a Release with the exe and its SHA-256. Tags with a suffix (`v1.3.0-beta.1`) become pre-releases.
Every push to `main` is also built, and the exe is kept as a downloadable artifact of the run.

Translations live in `TanchjimDesk/L.cs`: each text lists all eight languages side by side.
Only Italian and English have been reviewed by a native speaker so far; corrections to the others are welcome.

## Work on it yourself

Anyone can take a copy of this project and test or change it on their own PC, with an AI assistant or by hand.

**With [Claude Code](https://claude.com/claude-code)** (or any other coding assistant): clone the repo and start it in the folder.

```bash
git clone https://github.com/Max028/TanchjimDAC-DesktopAppPortable.git tanchjim-desk
cd tanchjim-desk
claude
```

Then ask in plain words, for example *"build the app and start it in LUNA simulation mode"* or *"explain how the volume is sent to the DAC"*.
In the browser you can also fork the repo and open your fork at [claude.ai/code](https://claude.ai/code):
reading and editing work there, but building and running a WPF app needs Windows, so test your changes locally.

**By hand**: open the folder in Visual Studio 2022, Rider or VS Code with the C# Dev Kit, then

```bash
dotnet run --project TanchjimDesk -- --demo=luna
```

`--demo=luna-at|luna|space` shows the app without a DAC plugged in; anything that talks to the DAC has to be tested on a real one.

To share a change, push it to your fork and open a pull request.

## Contributing

Help is welcome, especially in two areas. Each has its own form under [New issue](../../issues/new/choose):

- **LUNA and SPACE owners**: nobody has tested the app on these models yet. A short *LUNA / SPACE test report* helps a lot.
  You can preview what the app will show with `--demo=luna` or `--demo=space`.
- **Native speakers**: only Italian and English have been reviewed. Use *Translation fix*, or open a pull request on `TanchjimDesk/L.cs`.

For anything else, open a *Bug report* or a pull request.

## How it works

The DAC (Comtrue chip, vendor ID `2FC6`) exposes a HID interface next to the audio one. Commands are 7-byte output
reports `C1 A5 cmd p1 p2 00 00`; replies are read back with `HidD_GetInputReport` as `A1 A5 cmd d0 d1 d2 d3`.
Writes: `01` filter, `02` gain, `04` volume, `05` balance, `06` LED, `08` DAC mode, `09` DRE.
Reads: `A0` firmware, `A1` sample rate, `A2` volume and balance, `A3` filter/gain/LED, `A4` DAC mode/DRE.
See `TanchjimDesk/Dac/LunaProtocol.cs` and `HidDacTransport.cs`.

## Other apps in the series

Portable, unofficial Windows apps for other USB DACs, built on the same structure:

- [Leteciel Desk](https://github.com/Max028/LetecielDAC-DesktopAppPortable): LETECIEL Magivant and Magic Flute
  (volume, gain, filters, balance, LED, presets).
- [Hakugei Desk](https://github.com/Max028/HakugeiDAC-DesktopAppPortable): HAKUGEI ALC5686 ANC-DAC adapter
  (5-band parametric EQ stored in the DAC).

## Credits

- [tanchjim-web](https://github.com/IHaBiS02/tanchjim-web) (LUNA Control) by **IHaBiS02** documented the LUNA command set
  and first verified it on a real LUNA AT. Tanchjim Desk is a separate implementation in C#/WPF for Windows.
- Layout, colours and icons follow the official TANCHJIM app; the Asano Tanchi artwork, logo and icons belong to
  TANCHJIM (see [NOTICE.md](NOTICE.md)).
- Built on the same structure as [Leteciel Desk](https://github.com/Max028/LetecielDAC-DesktopAppPortable).
- Designed and written with [Claude Code](https://claude.com/claude-code) (Anthropic's Claude Opus 5.5),
  directed and tested on real hardware by **Max028**.

## License

Source code: [MIT](LICENSE), © 2026 Max028 and contributors. Artwork in `TanchjimDesk/Assets` is excluded, see [NOTICE.md](NOTICE.md).

Not affiliated with or endorsed by TANCHJIM. All trademarks belong to their respective owners.
