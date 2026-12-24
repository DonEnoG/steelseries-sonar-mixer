// Mixer for SteelSeries Sonar: was man einstellen kann. Sprache (Texte.cs), dunkel oder hell, zwei Tastenkuerzel, Autostart.
// Alles gilt sofort, einen Knopf zum Speichern gibt es nicht.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace SonarMixer
{
    // Gemerkt wird alles in einer kleinen Textdatei, eine Zeile je Einstellung: %LOCALAPPDATA%\SonarMixer\settings.txt. Ohne die Datei startet das Programm wie beim allerersten Mal.
    static class Merkzettel
    {
        static readonly Dictionary<string, string> alles = Lesen();
        static string Datei { get { return Steuerung.Ablage("settings.txt"); } }
        static Dictionary<string, string> Lesen()
        {
            var d = new Dictionary<string, string>();
            try { if (File.Exists(Datei)) foreach (var z in File.ReadAllLines(Datei)) { int i = z.IndexOf('='); if (i > 0) d[z.Substring(0, i).Trim()] = z.Substring(i + 1).Trim(); } } catch (Exception e) { Steuerung.Protokoll(e); }
            return d;
        }
        public static string Holen(string name) { string v; lock (alles) return alles.TryGetValue(name, out v) ? v : ""; }
        public static void Setzen(string name, string wert)
        {
            lock (alles)
            {
                alles[name] = wert;
                try { Directory.CreateDirectory(Path.GetDirectoryName(Datei)); File.WriteAllLines(Datei, alles.Select(p => p.Key + "=" + p.Value)); } catch (Exception e) { Steuerung.Protokoll(e); }
            }
        }
    }

    // Alle Farben an einer Stelle, jede einmal dunkel und einmal hell. Die Fenster holen sie sich mit {DynamicResource fName}, deshalb wechselt beim Umschalten alles sofort mit.
    static class Design
    {
        static readonly string[] Tafel =
        {
            // Name          dunkel       hell
            "fRahmen",       "#232B32",   "#E1E5EE",     // rund um alles
            "fKopf",         "#171F24",   "#FFFFFF",     // Kopf der Spalten
            "fReihe",        "#222931",   "#EDF0F6",     // Zeile mit dem Geraet, aufgeklappte Listen, Menue
            "fFeld",         "#2D343D",   "#F8F9FC",     // Flaeche hinter den Reglern, Zeilen in den Einstellungen
            "fAuswahl",      "#383E4A",   "#D9DFED",     // Maus drueber, und das Gewaehlte
            "fStark",        "#F2F4F9",   "#171F24",     // Ueberschriften
            "fText",         "#D0D9F6",   "#232B32",
            "fLeise",        "#98A1B7",   "#566076",
            "fBlass",        "#616978",   "#616978",
            "fKlein",        "#858EA4",   "#667085",
            "fViolett",      "#5168F4",   "#4B60DF",
            "fOrange",       "#FAA630",   "#AD5A00",
            "fLink",         "#7486FF",   "#4B60DF",
            "fGruen",        "#04C9AC",   "#007F6E",
            "fRot",          "#FF5359",   "#D3272F",
            "fAlarm",        "#E84D53",   "#D3363D",     // Geraet nicht verbunden, Fehlermeldung
            "fAlarmText",    "#D0D9F6",   "#FFFFFF",
            "fKnopf",        "#4B60DF",   "#4B60DF",
            "fKnopfHell",    "#5168F4",   "#5168F4",
            "fKnopfTief",    "#4558C9",   "#4558C9",
            "fKnopfText",    "#DCDEE3",   "#FFFFFF",
            "fKnopfTextHell","#F2F4F9",   "#FFFFFF",
            "fKnopfTextTief","#C6C8CD",   "#DCE1FF",
            "fRand",         "#484E5D",   "#BFC6D5",
            "fRad",          "#293239",   "#E9EDF4",     // Kreis hinter dem Zahnrad
            "fGriff",        "#4E5763",   "#B3BBCA",     // Bildlaufleiste, ausgeschalteter Schalter
            "fWeiss",        "#F2F4F9",   "#FFFFFF",
            "fTipp",         "#161A1F",   "#232B32",     // kleine Texte beim Zeigen, Prozent-Blase am Regler
            "fTippText",     "#D0D9F6",   "#F2F4F9",
            "fKasten",       "#232B32",   "#171F24",     // hinter dem weissen Logo, deshalb immer dunkel
            "fSchatten",     "#10000000", "#00000000",   // unter dem Griff am Regler
            "fFokus",        "#26D0D9F6", "#264B60DF",
            "fBahn",         "#232B32",   "#D5DBE7",     // Regler
            "fRegler",       "#F2F4F9",   "#2F3844",
            "fReglerStrich", "#4B60DF",   "#8C9BFF",
            "fPegel1",       "#02DDBC",   "#00B597",
            "fPegel2",       "#FAA630",   "#F2960F",
            "fPegel3",       "#FF5359",   "#EB4148",
        };
        static ResourceDictionary jetzt;
        public static bool Hell { get; private set; }
        public static event Action Geaendert;

        public static void Bereit() { if (jetzt == null) Anwenden(Merkzettel.Holen("theme") == "light"); }
        public static void Anwenden(bool hell)
        {
            var neu = new ResourceDictionary(); for (int i = 0; i < Tafel.Length; i += 3) neu[Tafel[i]] = Farbe.Von(Tafel[i + (hell ? 2 : 1)]);
            var alle = Application.Current.Resources.MergedDictionaries; alle.Add(neu); if (jetzt != null) alle.Remove(jetzt); jetzt = neu; Hell = hell;
            if (Geaendert != null) Geaendert();
        }
        public static void Waehlen(bool hell) { if (hell == Hell) return; Merkzettel.Setzen("theme", hell ? "light" : "dark"); Anwenden(hell); }
    }

    // Tasten, die von ueberall wirken: eine oeffnet und schliesst den Mixer, eine wechselt den Ausgang. Ab Werk ist nichts gesetzt, sonst nimmt das Programm vielleicht einem anderen die Tasten weg.
    sealed class Kuerzel
    {
        public static readonly Kuerzel Oeffnen = new Kuerzel(1, "shortcut"), Wechseln = new Kuerzel(2, "shortcut-switch"); static readonly Kuerzel[] Alle = { Oeffnen, Wechseln };
        static readonly KeyGestureConverter Form = new KeyGestureConverter(); static IntPtr fenster;
        public readonly int Nr; readonly string merkname; public KeyGesture Tasten { get; private set; }
        Kuerzel(int nr, string name) { Nr = nr; merkname = name; }

        public static void Bereit(IntPtr h) { fenster = h; foreach (var k in Alle) try { var s = Merkzettel.Holen(k.merkname); if (s != "") k.Belegen((KeyGesture)Form.ConvertFromInvariantString(s)); } catch (Exception e) { Steuerung.Protokoll(e); } }
        // Beim Druecken neuer Tasten ruhen die alten, sonst ginge das Fenster dabei zu.
        public static void Ruhe(bool an) { if (fenster == IntPtr.Zero) return; foreach (var k in Alle) if (k.Tasten != null) { if (an) UnregisterHotKey(fenster, k.Nr); else k.Anmelden(k.Tasten); } }
        public bool Belegen(KeyGesture k)
        {
            if (fenster != IntPtr.Zero) UnregisterHotKey(fenster, Nr);
            if (k != null && (Alle.Any(x => x != this && x.Tasten != null && x.Tasten.Key == k.Key && x.Tasten.Modifiers == k.Modifiers) || !Anmelden(k))) return false;       // hat schon das andere Kuerzel oder ein anderes Programm
            Tasten = k; return true;
        }
        public void Merken() { Merkzettel.Setzen(merkname, Tasten == null ? "" : Form.ConvertToInvariantString(Tasten)); }
        bool Anmelden(KeyGesture k) { return fenster == IntPtr.Zero || RegisterHotKey(fenster, Nr, (uint)k.Modifiers | 0x4000, (uint)KeyInterop.VirtualKeyFromKey(k.Key)); }

        public static string Name(ModifierKeys m, Key k)
        {
            string s = ((m & ModifierKeys.Control) != 0 ? Texte.Strg + " + " : "") + ((m & ModifierKeys.Alt) != 0 ? "Alt + " : "") + ((m & ModifierKeys.Shift) != 0 ? Texte.Umschalt + " + " : "") + ((m & ModifierKeys.Windows) != 0 ? "Win + " : "");
            if (k == Key.None) return s + "…";
            uint c = MapVirtualKey((uint)KeyInterop.VirtualKeyFromKey(k), 2) & 0x7FFF; bool block = k >= Key.NumPad0 && k <= Key.Divide;
            return s + (c > 32 && !block ? char.ToUpper((char)c).ToString() : k == Key.Space ? Texte.Leertaste : k.ToString());
        }
        [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr h, int id, uint dazu, uint taste);
        [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr h, int id);
        [DllImport("user32.dll")] static extern uint MapVirtualKey(uint taste, uint art);
    }

    // Die Seite hinter dem Knopf unten rechts. Sie liegt ueber dem Mixer und geht mit demselben Knopf, dem Pfeil, mit Esc und beim Schliessen des Fensters wieder weg.
    sealed partial class Steuerung
    {
        FrameworkElement einstellungen; Reihe spracheWahl; Panel sprachen; ToggleButton autostart, einstellKnopf; Eintrag dunkel, hell; FrameworkElement kuerzelSeite;
        sealed class KuerzelZeile { public Kuerzel K; public Button Knopf, Weg; public TextBlock Text; }
        KuerzelZeile[] kuerzel; KuerzelZeile wartet;       // wartet: in dieser Zeile sollen gerade neue Tasten gedrueckt werden

        void EinstellungenBauen()
        {
            einstellungen = F<FrameworkElement>("Einstellungen"); spracheWahl = F<Reihe>("SpracheWahl"); sprachen = F<Panel>("Sprachen"); autostart = F<ToggleButton>("AutostartKnopf");
            dunkel = F<Eintrag>("Dunkel"); hell = F<Eintrag>("Hell"); kuerzelSeite = F<FrameworkElement>("KuerzelSeite");
            einstellKnopf = F<ToggleButton>("EinstellKnopf"); einstellKnopf.Click += (o, e) => Einstellungen(einstellKnopf.IsChecked == true); F<Button>("EinstellungenZu").Click += (o, e) => Einstellungen(false);
            F<TextBlock>("Version").Text = "Version " + Assembly.GetExecutingAssembly().GetName().Version.ToString(2);

            Klappbar(spracheWahl, "SprachKlappe", sprachen);
            for (int i = -1; i < Texte.Codes.Length; i++) { int nr = i; var z = new Eintrag { Style = (Style)w.FindResource("Auswahl") }; z.Click += (o, e) => { Aufklappen(null); Texte.Waehlen(nr); }; sprachen.Children.Add(z); }
            dunkel.Click += (o, e) => Design.Waehlen(false); hell.Click += (o, e) => Design.Waehlen(true);
            kuerzel = new[] { Kuerzel.Oeffnen, Kuerzel.Wechseln }.Select(k => new KuerzelZeile { K = k, Knopf = F<Button>("KuerzelKnopf" + k.Nr), Weg = F<Button>("KuerzelWeg" + k.Nr), Text = F<TextBlock>("KuerzelText" + k.Nr) }).ToArray();
            foreach (var q in kuerzel) { var z = q; z.Knopf.Click += (o, e) => TastenWarten(wartet == z ? null : z); z.Weg.Click += (o, e) => { TastenWarten(null); z.K.Belegen(null); z.K.Merken(); KuerzelZeigen(); wurzel.Focus(); }; }
            F<Button>("KuerzelSeiteKnopf").Click += (o, e) => KuerzelSeite(true); F<Button>("KuerzelSeiteZu").Click += (o, e) => KuerzelSeite(false);
            w.PreviewMouseDown += (o, e) => { if (wartet != null && !wartet.Knopf.IsMouseOver) TastenWarten(null); };
            autostart.Click += (o, e) => { try { Autostart = autostart.IsChecked == true; } catch (Exception f) { Protokoll(f); } autostart.IsChecked = Autostart; };
            F<Button>("IntroKnopf").Click += (o, e) => { Verstecken(); WillkommenZeigen(); };

            Texte.StaticPropertyChanged += (o, e) => Beschriftung(); Design.Geaendert += () => { aus.Laut.InvalidateVisual(); ein.Laut.InvalidateVisual(); menue = null; }; Beschriftung();
        }

        void Einstellungen(bool auf)
        {
            einstellKnopf.IsChecked = auf; if (!auf && rueckmeldung != null) { Rueckmeldung(false); KuerzelSeite(false); }
            if (auf == (einstellungen.Visibility == Visibility.Visible)) return;
            TastenWarten(null); Aufklappen(null); einstellungen.Visibility = auf ? Visibility.Visible : Visibility.Collapsed; wurzel.Focus(); if (!auf) return;
            dunkel.IsChecked = !Design.Hell; hell.IsChecked = Design.Hell; autostart.IsChecked = Autostart;
        }

        // Was in Fenster.xaml an Texte.cs haengt, wechselt von selbst mit. Der Rest steht hier: beim Aufbauen, und noch einmal bei jedem Wechsel der Sprache.
        void Beschriftung()
        {
            for (int i = 0; i < sprachen.Children.Count; i++) { var z = (Eintrag)sprachen.Children[i]; z.Titel = i == 0 ? Texte.Automatisch + " (" + Texte.Namen[Texte.VonWindows] + ")" : Texte.Namen[i - 1]; z.IsChecked = i - 1 == Texte.Gewaehlt; AutomationProperties.SetName(z, z.Titel); }
            spracheWahl.Titel = ((Eintrag)sprachen.Children[Texte.Gewaehlt + 1]).Titel; AutomationProperties.SetName(spracheWahl, Texte.Sprache + ": " + spracheWahl.Titel);
            foreach (var p in new[] { aus, ein }) { AutomationProperties.SetName(p.Laut, p.Mikro ? Texte.LautMikro : Texte.LautMaster); AutomationProperties.SetName(p.Zahl, p.Mikro ? Texte.ZahlMikro : Texte.ZahlGeraet); }
            KuerzelZeigen(); menue = null; sigKlang = ""; if (stand != null) Anwenden(stand); else if (hinweis.Visibility == Visibility.Visible) Hinweis(grund);
        }

        // ---- Tastenkuerzel aufnehmen: anklicken, Tasten druecken, fertig. Esc bricht ab, Entf nimmt es wieder weg.

        void KuerzelSeite(bool auf)
        {
            if (auf == (kuerzelSeite.Visibility == Visibility.Visible)) return;
            TastenWarten(null); Aufklappen(null); PaarZeigen(); kuerzelSeite.Visibility = auf ? Visibility.Visible : Visibility.Collapsed; wurzel.Focus();
        }
        void KuerzelZeigen(string text = null)
        {
            foreach (var z in kuerzel)
            {
                var k = z.K.Tasten; bool hier = z == wartet; z.Text.Text = hier ? text ?? Texte.TastenDruecken : k == null ? Texte.Keins : Kuerzel.Name(k.Modifiers, k.Key);
                z.Text.SetResourceReference(TextBlock.ForegroundProperty, hier ? "fLink" : "fLeise"); z.Weg.Visibility = k != null && !hier ? Visibility.Visible : Visibility.Collapsed;
            }
        }
        void TastenWarten(KuerzelZeile z) { bool vorher = wartet != null; wartet = z; if (vorher != (z != null)) Kuerzel.Ruhe(z != null); KuerzelZeigen(); }

        void TasteAufnehmen(KeyEventArgs e)
        {
            e.Handled = true; if (e.IsRepeat) return;
            var k = e.Key == Key.System ? e.SystemKey : e.Key; var m = Keyboard.Modifiers;
            if (k == Key.Escape && m == 0) { TastenWarten(null); return; }
            if ((k == Key.Delete || k == Key.Back) && m == 0) { var z = wartet; TastenWarten(null); z.K.Belegen(null); z.K.Merken(); KuerzelZeigen(); return; }
            if (k == Key.LeftCtrl || k == Key.RightCtrl || k == Key.LeftAlt || k == Key.RightAlt || k == Key.LeftShift || k == Key.RightShift || k == Key.LWin || k == Key.RWin) { KuerzelZeigen(Kuerzel.Name(m, Key.None)); return; }
            KeyGesture g; try { g = new KeyGesture(k, m); } catch (NotSupportedException) { KuerzelZeigen(); return; }      // einzelne Buchstaben gehen nicht, die braucht man zum Schreiben
            var neu = wartet; if (!neu.K.Belegen(g)) { KuerzelZeigen(Texte.SchonBelegt); return; }
            neu.K.Merken(); TastenWarten(null);
        }
    }
}
