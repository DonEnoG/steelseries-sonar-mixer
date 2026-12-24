# Mixer for SteelSeries Sonar

A small volume mixer for [SteelSeries Sonar](https://steelseries.com/gg/sonar) that sits next to the Windows clock. Switch between headphones and speakers, change the microphone or a mic preset and set the volume, without opening the SteelSeries GG app.

<p align="center">
  <img src="docs/main.png" width="390" alt="The mixer in the dark theme: a master fader and a mic fader with live level, the selected devices above them">
  <img src="docs/light.png" width="390" alt="The same window in the light theme">
</p>

Sonar still does all the audio work. The mixer only operates it. It is an independent project and not made by SteelSeries.

## What it does

- Switches the output for all four Sonar channels (Game, Chat, Media, Aux) in one go.
- Has a hotkey that jumps back and forth between the last two outputs you used, such as headphones and speakers. It works from anywhere, also in a game, and a small label shows the new device for a moment.
- Switches the microphone and your favorite mic presets. Each preset shows the same icon as in the SteelSeries app.
- Has a master fader, a mic fader and two mute buttons, with a live level meter. The faders stay in sync with the ones in the SteelSeries app, in both directions.
- Tells you when the selected device is unplugged, or when the channels are spread over different devices.
- Goes louder than 100 %. If your headphones are too quiet even at full volume, press the **+** next to the device, up to 200 %. The mixer remembers this for each device, so your other headphones stay as they are.
- Hides devices you never use, such as a monitor without speakers. Right-click one in the list.
- Opens and closes with a click on its tray icon, with a keyboard shortcut of your choice, or when `SonarMixer.exe` is started again. So you can also put it on a mouse or keyboard button.
- Comes in a dark and a light theme.
- Speaks English, German, Spanish, French and Portuguese. It follows the language of Windows, and you can change it in the settings.
- Has a page for ideas and problems: write to the developer straight from the settings.

| Outputs | Mic presets | Settings | Idea or problem |
| :---: | :---: | :---: | :---: |
| <img src="docs/outputs.png" width="185" alt="The list of output devices, unfolded"> | <img src="docs/presets.png" width="185" alt="The list of favorite mic presets, unfolded"> | <img src="docs/settings.png" width="185" alt="The settings: language, theme, keyboard shortcuts, start with Windows, show the intro again, idea or problem"> | <img src="docs/feedback.png" width="185" alt="The page for ideas and problems: a text field, a field for a reply address and a Send button"> |

## Requirements

- Windows 10 (version 1903 or later) or Windows 11, 64-bit. The .NET Framework 4.8 it needs is already part of these.
- SteelSeries GG with Sonar turned on and the mixer in **Classic** mode. Streamer mode is not supported.

## Install

1. Download `SonarMixer.exe` from the [releases page](../../releases) and put it in a folder of your choice.
2. Start it. The first time, a short intro appears in the middle of the screen and shows you around in four pages. After that the mixer opens at the bottom right, and its icon with the two faders sits next to the clock. Windows 11 hides new icons behind the small arrow, from there you can drag it out.
3. The gear button at the bottom right of the mixer opens the settings. If you like the mixer, turn on **Start with Windows** there.

The file is not code-signed, so Windows may show a [SmartScreen warning](https://learn.microsoft.com/windows/apps/package-and-deploy/smartscreen-reputation) on the first start. If you would rather not run a downloaded exe, build it yourself. It takes a few seconds and needs no extra tools.

To remove it, turn off **Start with Windows**, right-click the tray icon, choose **Quit mixer** and delete the exe and the folder `%LOCALAPPDATA%\SonarMixer`. Quitting it first matters if a device is above 100 %: that is when Sonar gets its normal volume back.

<p align="center">
  <img src="docs/intro.png" width="300" alt="The first page of the intro">
  <img src="docs/thanks.png" width="448" alt="The last page of the intro, with confetti and a line about the developer">
</p>

## Build

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1
```

The script uses the C# compiler from Visual Studio or the Build Tools if you have them, and otherwise the one that ships with Windows. There are no packages and no downloads. The result is a single `SonarMixer.exe` of about 1 MB.

The address the *Idea or problem* page sends to is built into the download but is not part of this repository, to keep spam bots away. A build of your own therefore shows that sending is not set up. To send messages somewhere yourself, put one https address (a Discord webhook, for example) into `src/feedback-address.txt` before you build.

## Using it

| Action | Result |
| --- | --- |
| Click the tray icon | Open or close the mixer |
| Right-click the tray icon | Menu: open SteelSeries GG, settings, quit |
| Gear at the top of a column | Open SteelSeries GG |
| Gear button at the bottom right | Settings of the mixer |
| Mouse wheel over a column | Volume in steps of 2 % |
| Arrow keys right after opening | Master volume |
| Click a device or preset | Unfold the list |
| Drag a device in the list | Change the order, the mixer remembers it |
| Right-click a device in the list | Hide it, or show the hidden ones again |
| **+** and **−** next to the output | Volume of that device in steps of 5 %, up to 200 %. Hold the button to keep going |
| Click the percentage | Type the volume of that device |
| `Esc` or a click elsewhere | Close |

## Settings

| Setting | What it does |
| --- | --- |
| Language | Automatic (the language of Windows), or English, Deutsch, Español, Français, Português |
| Theme | Dark or light |
| Keyboard shortcuts | One opens and closes the mixer, one switches the output. Both work from anywhere. Click the row and press the keys. Nothing is set by default, so the mixer does not take keys away from other programs |
| Start with Windows | Starts in the background, tray icon only |
| Show the intro again | Plays the intro from the first start once more |
| Idea or problem? Write to me | Opens a page where you can send the developer an idea, a wish or a problem |

Every change applies at once. The settings are stored in `%LOCALAPPDATA%\SonarMixer\settings.txt`.

## Command line

| Switch | Effect |
| --- | --- |
| *(none)* | Show the mixer. If it is already running: open or close it |
| `--start` | Start in the background, tray icon only |
| `--show` | Show the mixer, never close it |
| `--switch` | Let the running mixer switch the output, just like the hotkey. Handy for a Stream Deck or a macro key |
| `--quit` | Quit the running mixer |
| `--lang en` | Use this language for this start: `en`, `de`, `es`, `fr` or `pt` |
| `--screenshots <folder> [demo] [light] [2x]` | Write pictures of every page. `demo` uses made-up devices and works without SteelSeries GG |
| `--measure <seconds> <file>` | Measure CPU time and memory, see below |

## How it works

SteelSeries GG writes the address of its local service to `%ProgramData%\SteelSeries\GG\coreProps.json`. The mixer asks that service where Sonar is and then sends Sonar the same kind of commands its own mixer uses. Device names, device volume and the level meter come from the Windows audio interface (Core Audio).

- Your audio settings stay on your PC. To control Sonar, the mixer only connects to the PC it runs on (`127.0.0.1`) and refuses any other address.
- There are two things that reach the internet, and both only happen when you press a button. **Start a project** opens scalpello.de in your browser. **Send** on the page *Idea or problem* sends the developer what you wrote there, what you put into the reply field, and the version and language of the mixer. It arrives in a Discord channel. Nothing else is sent, and nothing is sent in the background.
- The level meter reads the peak value Windows already calculates. Nothing is recorded.
- Up to 100 %, the number next to the device is its Windows volume. Above that, Windows stays at 100 % and the mixer turns up the gain that Sonar has in every channel, the same one its presets use. 200 % means 10 dB more, which sounds about twice as loud. After that comes a limiter (Sonar's own, or the one in Windows for Chat), so quiet sounds get louder and loud ones do not crackle. When Sonar changes the gain itself, for example with another preset, the mixer adds the extra volume again. When you quit the mixer, Sonar gets its own values back.
- When you switch a device, the mixer also checks that Sonar's virtual devices are still the default in Windows. Driver updates sometimes change that. If so, it sets them back.
- An open SteelSeries window does not notice changes made by other programs. To keep its faders in sync, the mixer moves Sonar's virtual device by 0.2 % and back, which makes Sonar report the new state. After a preset change it asks the SteelSeries app to load Sonar's state again.
- On disk it only writes `settings.txt`, `device-order.txt`, `preset-icons.txt` and `errors.log` in `%LOCALAPPDATA%\SonarMixer`. In the registry it only writes the autostart entry, and only if you turn it on. The gain above 100 % goes through Sonar's own driver, which keeps it with its other settings.
- The SteelSeries logo on the first page of the intro and the icons of the mic presets are read from the SteelSeries GG on your PC while the mixer runs. The preset icons are remembered in `preset-icons.txt` so the large SteelSeries file is only read again after an update. If they cannot be found, a preset shows its first letter instead. No file from SteelSeries is part of this project.

## What it costs

Measured with `SonarMixer.exe --measure 10 result.txt` on a Ryzen 7 5700X with Windows 11:

| | CPU | Memory |
| --- | --- | --- |
| Mixer closed | below 0.1 % of one core | 64 MB committed, about 5 MB of it in RAM |
| Mixer open | about 2 % of one core | 64 MB committed, about 79 MB in RAM including shared Windows files |

A few seconds after the mixer closes, no timer is running any more and it just waits for a click. Only when Sonar cannot be reached does it keep trying, every five seconds for up to five minutes. The intro and the confetti only draw while they move. The window is drawn by the processor and not by the graphics card.

## Limits

- It has been tested on one PC so far. If something looks wrong on yours, please open an issue. `%LOCALAPPDATA%\SonarMixer\errors.log` helps, but read through it before you post it.
- Sonar's local interface is not documented by SteelSeries. An update of SteelSeries GG can break the mixer at any time.
- Classic mode only, and one output for all channels. To send each channel to a different device, use the SteelSeries app.
- Volume above 100 % only lasts while the mixer is running, in the background is enough. It helps most with quiet sounds: voices, footsteps, films. Music that is already mastered loud only gets a little louder. If the mixer cannot find Sonar's gain on your PC, there is no **+**.
- The Spanish, French and Portuguese texts have not been checked by native speakers yet. Corrections are welcome.

## The source code

Names and comments are in German. A small dictionary: *Ausgang* output, *Eingang* input, *Laut* volume, *Lauter* louder, *Stumm* mute, *Regler* fader, *Pegel* level, *Spalte* column, *Kachel* tile, *Zeichen* icon, *Bildchen* small picture, *Rückmeldung* feedback, *Einstellungen* settings, *Willkommen* welcome.

| File | Content |
| --- | --- |
| `src/Programm.cs` | Window, tray icon, menu, startup |
| `src/Ton.cs` | Sonar's local interface and Windows Core Audio |
| `src/Lauter.cs` | Louder than 100 %: Sonar's gain, remembered for each device |
| `src/Fenster.xaml` | Layout and styles of the mixer |
| `src/Einstellungen.cs` | Settings, the colors of both themes, the keyboard shortcuts |
| `src/Willkommen.xaml`, `src/Willkommen.cs` | The intro and its four pages |
| `src/Feier.cs` | The face and the confetti on the last page |
| `src/Texte.cs` | All texts in five languages |
| `src/Zeichen.cs` | The icons |
| `src/Json.cs` | A small JSON reader, so the large .NET one does not have to be loaded |
| `src/Wechsel.cs` | The hotkey that switches the output, and its small label |
| `src/Bildchen.cs` | Reads the icons of the mic presets from the installed SteelSeries GG |
| `src/Post.cs` | The page *Idea or problem* and sending its message |
| `src/Probe.cs` | The `--measure` run |

## Who made this

I'm Nurettin Öcel, founder of [Scalpello](https://scalpello.de/), an IT and design agency. I had to open SteelSeries GG every single time I wanted to switch devices, and it really annoyed me. So I built my own little mixer, and now I'm sharing it with you.

## License

The code and the icons are under the [MIT License](LICENSE). The typeface is a modified version of [Inter](https://github.com/rsms/inter) under the [SIL Open Font License](src/schrift/OFL.txt), see [src/schrift/README.md](src/schrift/README.md). The photo `src/foto.jpg` shows the author and is not part of the MIT License. If you publish your own version, please replace it.

Layout and colors follow Sonar's mixer so the window feels familiar next to it. This is an independent project. It is not made, supported or endorsed by SteelSeries. SteelSeries and the names of its products belong to SteelSeries ApS.
