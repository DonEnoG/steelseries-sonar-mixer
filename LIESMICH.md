# Mixer für SteelSeries Sonar

Ein kleiner Ton-Mixer für [SteelSeries Sonar](https://steelseries.com/gg/sonar), direkt neben der Windows-Uhr. Du wechselst zwischen Kopfhörer und Boxen, stellst das Mikrofon oder eine Mikro-Voreinstellung um und machst lauter oder leiser, ohne die SteelSeries-App zu öffnen.

Die Arbeit macht weiter Sonar. Der Mixer bedient es nur. Er ist ein eigenes Projekt und kommt nicht von SteelSeries.

*English description: [README.md](README.md)*

## Was er kann

- Er stellt den Ausgang für alle vier Sonar-Kanäle (Game, Chat, Media, Aux) auf einmal um.
- Er stellt das Mikrofon um und wechselt zwischen deinen Mikro-Favoriten.
- Er hat einen Regler für alles, einen für das Mikrofon und zwei Stumm-Knöpfe. Die Regler laufen mit denen in der SteelSeries-App mit, in beide Richtungen.
- Er zeigt an, wenn das gewählte Gerät nicht angeschlossen ist.
- Er geht auf und zu mit einem Klick auf sein Symbol, mit einem Tastenkürzel deiner Wahl, oder wenn du `SonarMixer.exe` noch einmal startest. So kannst du ihn auch auf eine Taste legen.
- Es gibt ihn dunkel und hell.
- Er spricht Deutsch, Englisch, Spanisch, Französisch und Portugiesisch. Von selbst nimmt er die Sprache von Windows. In den Einstellungen kannst du sie ändern.

## Was du brauchst

- Windows 10 (ab Version 1903) oder Windows 11, 64 Bit.
- SteelSeries GG mit eingeschaltetem Sonar. Der Mixer dort muss auf **Classic** stehen. Der Streamer-Modus geht nicht.

## Einrichten

1. Lade `SonarMixer.exe` von der [Seite mit den Versionen](../../releases) herunter und lege die Datei in einen Ordner deiner Wahl.
2. Starte sie. Beim ersten Mal kommt mitten im Bildschirm ein kurzes Intro mit vier Seiten. Danach öffnet sich der Mixer unten rechts, und sein Symbol mit den zwei Reglern sitzt neben der Uhr. Windows 11 versteckt neue Symbole hinter dem kleinen Pfeil, von dort kannst du es herausziehen.
3. Der Knopf mit dem Zahnrad unten rechts im Mixer öffnet die Einstellungen: Sprache, dunkel oder hell, Tastenkürzel, mit Windows starten, Intro noch mal zeigen.

Die Datei ist nicht signiert. Deshalb kann Windows beim ersten Start warnen.

Zum Entfernen schaltest du **Mit Windows starten** aus, klickst mit rechts auf das Symbol, wählst **Mixer beenden** und löschst die Datei und den Ordner `%LOCALAPPDATA%\SonarMixer`.

## Selbst bauen

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1
```

Du musst dafür nichts installieren. Der nötige Compiler steckt schon in Windows.

## Gut zu wissen

- Der Mixer spricht nur mit deinem eigenen PC, nie mit dem Internet. Er nimmt nichts auf. Nur der Knopf **Projekt anfragen** öffnet scalpello.de im Browser.
- Ist er zu, braucht er praktisch keine Rechenzeit. Ist er offen, sind es etwa 2 % von einem einzigen Prozessor-Kern.
- Das Logo von SteelSeries auf der ersten Seite vom Intro holt er sich aus dem SteelSeries GG auf deinem PC. Dem Projekt liegt keine Datei von SteelSeries bei.
- Bis jetzt ist er nur auf einem PC getestet.
- SteelSeries beschreibt die Verbindung zu Sonar nicht öffentlich. Ein Update von SteelSeries kann den Mixer deshalb jederzeit stören.

## Von wem er ist

Ich bin Nurettin Öcel, Gründer von [Scalpello](https://scalpello.de/), einer IT- und Designagentur. Ich musste jedes Mal SteelSeries öffnen, nur um das Gerät zu wechseln, und das hat mich echt genervt. Also habe ich mir das selbst gebaut und teile es jetzt mit euch.

## Lizenz

Der Quelltext und die Symbole stehen unter der [MIT-Lizenz](LICENSE): Jeder darf sie benutzen, ändern und weitergeben. Die Schrift ist eine geänderte Fassung von [Inter](https://github.com/rsms/inter) und steht unter der [SIL Open Font License](src/schrift/OFL.txt). Das Foto `src/foto.jpg` zeigt den Entwickler und gehört nicht zur MIT-Lizenz.

Der Mixer ist ein eigenes Projekt. Er gehört nicht zu SteelSeries und wird von SteelSeries nicht unterstützt. SteelSeries und die Namen der Produkte gehören SteelSeries ApS.
