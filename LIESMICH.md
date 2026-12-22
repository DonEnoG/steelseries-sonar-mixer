# Tonpult

Ein kleines Ton-Fenster für [SteelSeries Sonar](https://steelseries.com/gg/sonar), direkt neben der Windows-Uhr.

Ein Klick auf das Symbol, und du siehst einen Ausgang, ein Mikrofon und zwei Regler. Die Arbeit macht weiter Sonar. Tonpult bedient es nur. So musst du nicht jedes Mal die große SteelSeries-App öffnen, um vom Kopfhörer auf die Boxen zu wechseln.

*English description: [README.md](README.md)*

## Was es kann

- Es stellt den Ausgang für alle vier Sonar-Kanäle (Game, Chat, Media, Aux) auf einmal um.
- Es stellt das Mikrofon um und wechselt zwischen deinen Mikro-Favoriten.
- Es hat einen Regler für alles, einen für das Mikrofon und zwei Stumm-Knöpfe. Die Regler laufen mit denen in der SteelSeries-App mit, in beide Richtungen.
- Es zeigt an, wenn das gewählte Gerät nicht angeschlossen ist.
- Startest du `Tonpult.exe` noch einmal, geht das Fenster auf oder zu. So kannst du es auf eine Taste legen.
- Es spricht Deutsch und Englisch, je nach Windows.

## Was du brauchst

- Windows 10 (ab Version 1903) oder Windows 11, 64 Bit.
- SteelSeries GG mit eingeschaltetem Sonar. Der Mixer muss auf **Classic** stehen. Der Streamer-Modus geht nicht.

## Einrichten

1. Lade `Tonpult.exe` von der [Seite mit den Versionen](../../releases) herunter und lege die Datei in einen Ordner deiner Wahl.
2. Starte sie. Neben der Uhr erscheint das Symbol mit den zwei Reglern. Windows 11 versteckt neue Symbole hinter dem kleinen Pfeil, von dort kannst du es herausziehen.
3. Soll es immer mitstarten: Rechtsklick auf das Symbol, dann **Mit Windows starten**.

Die Datei ist nicht signiert. Deshalb kann Windows beim ersten Start warnen.

Zum Entfernen schaltest du **Mit Windows starten** aus, wählst **Tonpult beenden** und löschst die Datei und den Ordner `%LOCALAPPDATA%\Tonpult`.

## Selbst bauen

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1
```

Du musst dafür nichts installieren. Der nötige Compiler steckt schon in Windows.

## Gut zu wissen

- Tonpult spricht nur mit deinem eigenen PC, nie mit dem Internet. Es nimmt nichts auf.
- Ist das Fenster zu, braucht es praktisch keine Rechenzeit. Ist es offen, sind es etwa 1 bis 2 % von einem einzigen Prozessor-Kern.
- Bis jetzt ist es nur auf einem PC getestet.
- SteelSeries beschreibt die Verbindung zu Sonar nicht öffentlich. Ein Update von SteelSeries kann Tonpult deshalb jederzeit stören.

## Lizenz

Der Quelltext und die Symbole stehen unter der [MIT-Lizenz](LICENSE): Jeder darf sie benutzen, ändern und weitergeben. Die Schrift ist eine geänderte Fassung von [Inter](https://github.com/rsms/inter) und steht unter der [SIL Open Font License](src/schrift/OFL.txt).

Tonpult ist ein eigenes Projekt. Es gehört nicht zu SteelSeries und wird von SteelSeries nicht unterstützt. SteelSeries und die Namen der Produkte gehören SteelSeries ApS.
