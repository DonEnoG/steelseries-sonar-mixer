# Tonpult

A small volume window for [SteelSeries Sonar](https://steelseries.com/gg/sonar), right next to the Windows clock.

Click the tray icon and you get one output, one microphone and two faders. Sonar still does all the audio work. Tonpult only operates it, so you don't have to open the full SteelSeries app to switch from headphones to speakers.

<p align="center"><img src="docs/main.png" width="406" alt="The Tonpult window: a master fader and a mic fader with live level, the selected devices above them"></p>

*Deutsche Beschreibung: [LIESMICH.md](LIESMICH.md)*

## What it does

- Switches the output for all four Sonar channels (Game, Chat, Media, Aux) in one go.
- Switches the microphone and your favorite mic presets.
- Has a master fader, a mic fader and two mute buttons, with a live level meter. The faders stay in sync with the ones in the SteelSeries app, in both directions.
- Tells you when the selected device is unplugged, or when the channels are spread over different devices.
- Shows the volume Windows has stored for the device. Click the number to type a new one.
- Opens and closes when `Tonpult.exe` is started again, so you can put it on a keyboard or mouse button.
- Speaks English and German and follows the language of Windows.

| Outputs | Mic presets |
| :---: | :---: |
| <img src="docs/outputs.png" width="380" alt="The list of output devices, unfolded"> | <img src="docs/presets.png" width="380" alt="The list of favorite mic presets, unfolded"> |

## Requirements

- Windows 10 (version 1903 or later) or Windows 11, 64-bit. The .NET Framework 4.8 it needs is already part of these.
- SteelSeries GG with Sonar turned on and the mixer in **Classic** mode. Streamer mode is not supported.

## Install

1. Download `Tonpult.exe` from the [releases page](../../releases) and put it in a folder of your choice.
2. Start it. The icon with the two faders appears next to the clock. Windows 11 hides new icons behind the small arrow, from there you can drag it out.
3. If you like it, right-click the icon and choose **Start with Windows**.

The file is not code-signed, so Windows may show a [SmartScreen warning](https://learn.microsoft.com/windows/apps/package-and-deploy/smartscreen-reputation) on the first start. If you would rather not run a downloaded exe, build it yourself. It takes a few seconds and needs no extra tools.

To remove it, turn off **Start with Windows**, choose **Quit Tonpult** and delete the exe and the folder `%LOCALAPPDATA%\Tonpult`.

## Build

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1
```

The script uses the C# compiler from Visual Studio or the Build Tools if you have them, and otherwise the one that ships with Windows. There are no packages and no downloads. The result is a single `Tonpult.exe` of less than 1 MB.

## Using it

| Action | Result |
| --- | --- |
| Click the tray icon | Open or close the window |
| Right-click the tray icon | Menu: open SteelSeries GG, start with Windows, quit |
| Mouse wheel over a column | Volume in steps of 2 % |
| Arrow keys right after opening | Master volume |
| Click a device or preset | Unfold the list |
| Drag a device in the list | Change the order, Tonpult remembers it |
| Click the percentage | Type the Windows volume of that device |
| `Esc` or a click elsewhere | Close |

Command line:

| Switch | Effect |
| --- | --- |
| *(none)* | Show the window. If Tonpult is already running: open or close it |
| `--start` | Start in the background, tray icon only |
| `--show` | Show the window, never close it |
| `--quit` | Quit the running Tonpult |
| `--lang en` or `--lang de` | Set the language |
| `--screenshots <folder> [demo] [2x]` | Write pictures of the window. `demo` uses made-up devices and works without SteelSeries GG |
| `--measure <seconds> <file>` | Measure CPU time and memory, see below |

## How it works

SteelSeries GG writes the address of its local service to `%ProgramData%\SteelSeries\GG\coreProps.json`. Tonpult asks that service where Sonar is and then sends Sonar the same kind of commands its own mixer uses. Device names, device volume and the level meter come from the Windows audio interface (Core Audio).

- Everything stays on your PC. Tonpult only connects to the PC it runs on (`127.0.0.1`) and refuses any other address.
- The level meter reads the peak value Windows already calculates. Nothing is recorded.
- When you switch a device, Tonpult also checks that Sonar's virtual devices are still the default in Windows. Driver updates sometimes change that. If so, it sets them back.
- An open SteelSeries window does not notice changes made by other programs. To keep its faders in sync, Tonpult moves Sonar's virtual device by 0.2 % and back, which makes Sonar report the new state. After a preset change it asks the SteelSeries app to load Sonar's state again.
- On disk it only writes `device-order.txt` and `errors.log` in `%LOCALAPPDATA%\Tonpult`. In the registry it only writes the autostart entry, and only if you turn it on.

## What it costs

Measured with `Tonpult.exe --measure 20 result.txt` on a Ryzen 7 5700X with Windows 11:

| | CPU | Memory |
| --- | --- | --- |
| Window closed | below 0.1 % of one core | 64 MB committed, 5 to 15 MB of it in RAM |
| Window open, silence | about 1.3 % of one core | 64 MB committed, about 78 MB in RAM including shared Windows files |
| Window open, audio playing | about 2.2 % of one core | the same |

A few seconds after the window closes, no timer is running any more and Tonpult just waits for a click. Only when Sonar cannot be reached does it keep trying, every five seconds for up to five minutes. The window is drawn by the processor and not by the graphics card.

## Limits

- It has been tested on one PC so far. If something looks wrong on yours, please open an issue. `%LOCALAPPDATA%\Tonpult\errors.log` helps, but read through it before you post it.
- Sonar's local interface is not documented by SteelSeries. An update of SteelSeries GG can break Tonpult at any time.
- Classic mode only, and one output for all channels. To send each channel to a different device, use the SteelSeries app.

## The source code

Names and comments are in German. A small dictionary: *Ausgang* output, *Eingang* input, *Laut* volume, *Stumm* mute, *Regler* fader, *Pegel* level, *Spalte* column, *Kachel* tile, *Zeichen* icon.

| File | Content |
| --- | --- |
| `src/Programm.cs` | Window, tray icon, menu, startup |
| `src/Ton.cs` | Sonar's local interface and Windows Core Audio |
| `src/Fenster.xaml` | Layout and styles of the window |
| `src/Texte.cs` | All texts, English and German |
| `src/Zeichen.cs` | The icons |
| `src/Json.cs` | A small JSON reader, so the large .NET one does not have to be loaded |
| `src/Probe.cs` | The `--measure` run |

## Related projects

- [SonarMiniMixer](https://github.com/msftMyt/SonarMiniMixer), another tray controller for Sonar
- [sonar-rev](https://github.com/wex/sonar-rev), notes on Sonar's local interface
- [steelseries-sonar-py](https://github.com/Mark7888/steelseries-sonar-py), control Sonar from Python

## License

The code and the icons are under the [MIT License](LICENSE). The typeface is a modified version of [Inter](https://github.com/rsms/inter) under the [SIL Open Font License](src/schrift/OFL.txt), see [src/schrift/README.md](src/schrift/README.md).

Layout and colors follow Sonar's mixer so the window feels familiar next to it. Tonpult is an independent project. It is not made, supported or endorsed by SteelSeries. SteelSeries and the names of its products belong to SteelSeries ApS.
