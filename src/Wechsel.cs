// Mixer for SteelSeries Sonar: per Taste zwischen zwei Ausgaengen wechseln, und die kleine Anzeige dazu.
//
// Einzustellen gibt es nichts ausser der Taste: gemerkt werden die letzten beiden Geraete, die in Benutzung waren, und dazwischen springt sie hin und her,
// so wie Alt+Tab zwischen Fenstern. Das passt, egal welche Geraete jemand hat. Ist eins davon gerade nicht da, kommt das naechste aus der Liste dran.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace SonarMixer
{
    static class Wechsel
    {
        const string Jetzt = "output-now", Davor = "output-before";

        public static void Merken(string id)
        {
            string alt = Merkzettel.Holen(Jetzt); if (id == "" || Gleich(id, alt)) return;
            if (alt != "") Merkzettel.Setzen(Davor, alt); Merkzettel.Setzen(Jetzt, id);
        }

        // Wohin die Taste springt. jetzt "": die Kanaele laufen gerade ueber verschiedene Geraete, dann zuerst zurueck auf das zuletzt benutzte. null: es gibt kein zweites Geraet.
        public static Geraet Ziel(string jetzt, IEnumerable<Geraet> geraete) { return Ziel(jetzt, geraete, Merkzettel.Holen(Jetzt), Merkzettel.Holen(Davor)); }
        public static Geraet Ziel(string jetzt, IEnumerable<Geraet> geraete, string zuletzt, string davor)
        {
            var da = geraete.Where(g => g.Aktiv && !Gleich(g.Id, jetzt)).ToList();
            foreach (var id in jetzt == "" ? new[] { zuletzt, davor } : new[] { davor, zuletzt }) { var g = da.FirstOrDefault(x => Gleich(x.Id, id)); if (g != null) return g; }
            return da.FirstOrDefault();
        }
        static bool Gleich(string a, string b) { return string.Equals(a, b, StringComparison.OrdinalIgnoreCase); }
    }

    sealed partial class Steuerung
    {
        bool wechselt;

        // Der eine Ausgang, ueber den alles laeuft. "": keiner, oder die Kanaele sind verteilt.
        static string EinAusgang(Stand s) { var l = Sonar.Kanaele.Select(k => { string v; return s.Wege.TryGetValue(k, out v) ? v : ""; }).Distinct(StringComparer.OrdinalIgnoreCase).ToList(); return l.Count == 1 ? l[0] : ""; }
        static void GeraetMerken(Stand s) { string id = EinAusgang(s); if (s.Ausgaenge.Any(g => g.Aktiv && string.Equals(g.Id, id, StringComparison.OrdinalIgnoreCase))) Wechsel.Merken(id); }
        IEnumerable<Geraet> Sortiert(Stand s) { return s.Ausgaenge.Where(g => !aus.Versteckt.Contains(g.Voll)).OrderBy(g => { int i = ordnung.IndexOf(g.Id); return i < 0 ? 999 : i; }); }

        async void Wechseln()
        {
            if (wechselt || willkommen != null) return;       // noch beim letzten Druck
            wechselt = true; aenderung++; sendet++; string titel = Texte.ArtAusgang, text; Exception fehler = null; WinTon.Frisch();
            await nacheinander.WaitAsync();
            try
            {
                var s = await Task.Run(() => Sonar.Lesen()); GeraetMerken(s);       // erst nachsehen: vielleicht wurde inzwischen in SteelSeries umgestellt
                var ziel = Wechsel.Ziel(EinAusgang(s), Sortiert(s)); text = ziel == null ? Texte.KeinZweites : ziel.Name;
                if (ziel != null) { titel = string.Format(Texte.NichtErreichbar, ziel.Name); await Task.Run(() => Sonar.Ausgang(ziel.Id)); titel = Texte.ArtAusgang; Wechsel.Merken(ziel.Id); }
            }
            catch (SonarFehlt e) { text = titel != Texte.ArtAusgang ? titel : e.Grund == Grund.Aus ? Texte.AusTitel : e.Grund == Grund.Startet ? Texte.StartetTitel : e.Grund == Grund.SonarAus ? Texte.SonarAusTitel : e.Grund == Grund.Streamer ? Texte.StreamerTitel : Texte.FehlerTitel; titel = Texte.ArtAusgang; if (e.Grund == Grund.Fehler) fehler = e; }
            catch (Exception e) { text = Texte.FehlerTitel; titel = Texte.ArtAusgang; fehler = e; }
            finally { nacheinander.Release(); }
            sendet--; aenderung++; wechselt = false; if (fehler != null) Protokoll(fehler);
            if (!offen) AnzeigeZeigen(titel, text); Auffrischen(true);       // im offenen Mixer sieht man es ohnehin
        }

        // Auf der Seite mit den Tastenkuerzeln steht, zwischen welchen beiden Geraeten die Taste gerade springt.
        void PaarZeigen()
        {
            string t = "";
            if (stand != null) { string id = EinAusgang(stand); var a = stand.Ausgaenge.FirstOrDefault(g => string.Equals(g.Id, id, StringComparison.OrdinalIgnoreCase)); var z = Wechsel.Ziel(id, Sortiert(stand)); t = z == null ? Texte.KeinZweites : a == null ? z.Name : a.Name + "  ↔  " + z.Name; }
            F<TextBlock>("WechselPaar").Text = t;
        }

        // ---- Die Anzeige: unten rechts kurz der Name des neuen Geraets. Sie nimmt keinen Klick und keinen Fokus an, ein Spiel laeuft also einfach weiter.

        Window anzeige; TextBlock anzeigeTitel, anzeigeText; readonly DispatcherTimer anzeigeWeg = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1500) };

        FrameworkElement AnzeigeBauen()
        {
            Func<string, double, string, TextBlock> zeile = (schrift, gross, farbe) => { var t = new TextBlock { FontFamily = (FontFamily)w.FindResource(schrift), FontSize = gross, MaxWidth = 300, TextTrimming = TextTrimming.CharacterEllipsis }; t.SetResourceReference(TextBlock.ForegroundProperty, farbe); return t; };
            anzeigeTitel = zeile("Klein", 11, "fLeise"); anzeigeText = zeile("KleinFett", 15, "fStark"); anzeigeText.Margin = new Thickness(0, 2, 0, 0);
            var s = new StackPanel(); s.Children.Add(anzeigeTitel); s.Children.Add(anzeigeText);
            var b = new Border { CornerRadius = new CornerRadius(8), Padding = new Thickness(18, 12, 18, 13), MinWidth = 180, Child = s, UseLayoutRounding = true }; b.SetResourceReference(Border.BackgroundProperty, "fRahmen"); return b;
        }

        void AnzeigeZeigen(string titel, string text)
        {
            if (anzeige == null)
            {
                anzeige = new Window { WindowStyle = WindowStyle.None, AllowsTransparency = true, Background = Brushes.Transparent, ShowInTaskbar = false, ShowActivated = false, Focusable = false, IsHitTestVisible = false, ResizeMode = ResizeMode.NoResize, Topmost = true, Left = -20000, Top = -20000, Width = 180, Height = 60, Title = Texte.Name, Content = AnzeigeBauen() };
                var h0 = new WindowInteropHelper(anzeige).EnsureHandle(); SetWindowLongPtr(h0, -20, (IntPtr)((long)GetWindowLongPtr(h0, -20) | 0x08000000 | 0x80 | 0x20));       // nie aktiv, nicht in Alt+Tab, Klicks gehen hindurch
                anzeigeWeg.Tick += (o, e) => { anzeigeWeg.Stop(); var weg = new DoubleAnimation(0, TimeSpan.FromMilliseconds(Bewegt ? 180 : 0)); weg.Completed += (p, q) => { if (anzeigeWeg.IsEnabled) return; anzeige.Hide(); if (!offen) Speicher(); }; ((UIElement)anzeige.Content).BeginAnimation(UIElement.OpacityProperty, weg); };
            }
            var c = (FrameworkElement)anzeige.Content; anzeigeTitel.Text = titel; anzeigeText.Text = text; c.InvalidateMeasure(); c.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            double b = Math.Ceiling(c.DesiredSize.Width), h = Math.Ceiling(c.DesiredSize.Height); anzeige.Width = b; anzeige.Height = h; if (!anzeige.IsVisible) anzeige.Show();
            MONITORINFO mi; double f = Bildschirm(out mi); int rand = (int)Math.Round(12 * f), bp = (int)Math.Round(b * f), hp = (int)Math.Round(h * f);
            SetWindowPos(new WindowInteropHelper(anzeige).Handle, (IntPtr)(-1), mi.Arbeit.R - bp - rand, mi.Arbeit.B - hp - rand, bp, hp, 0x10);
            anzeigeWeg.Stop(); anzeigeWeg.Start(); c.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(1, TimeSpan.FromMilliseconds(Bewegt ? 120 : 0)));
        }

        public void KuerzelBild(string datei, double mal) { Einstellungen(true); KuerzelSeite(true); Bild(datei, "", -1, mal); }
        public void AnzeigeBild(string datei, double mal)
        {
            var c = AnzeigeBauen(); anzeigeTitel.Text = Texte.ArtAusgang; anzeigeText.Text = Wechsel.Ziel(EinAusgang(stand), Sortiert(stand)).Name; c.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity)); c.Arrange(new Rect(c.DesiredSize)); c.UpdateLayout(); Malen(c, c.DesiredSize, mal, datei);
        }
    }
}
