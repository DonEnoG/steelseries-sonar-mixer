// Mixer for SteelSeries Sonar: eine Idee oder ein Problem an den Entwickler schicken.
//
// Die Seite liegt in den Einstellungen hinter "Idee oder Problem? Schreib mir". Gesendet wird erst, wenn jemand auf Senden drueckt, und dann nur:
// der Text, was im Feld fuer die Antwort steht, und Version und Sprache des Mixers. Nichts ueber den PC, nichts ueber die Person.
// Wohin es geht, steht nicht im Quelltext: build.ps1 legt die Adresse aus der Datei src\feedback-address.txt bei, wenn es sie gibt (sie gehoert nicht
// zum Projekt, siehe .gitignore). Ohne diese Datei zeigt die Seite, dass das Senden in dieser Fassung nicht eingerichtet ist.
// Die Nachricht hat die Form, die ein Discord-Webhook erwartet.
using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace SonarMixer
{
    static class Post
    {
        public const int Mindestens = 3, Laenge = 4000, KontaktLaenge = 100;       // 4000: mehr nimmt Discord in einer Nachricht nicht an (4096). Das Feld laesst nicht mehr zu, also kommt alles ungekuerzt an.
        public static bool Vorfuehren;          // nur fuer die Bilder der Beschreibung: die Seite sieht aus wie eingerichtet, gesendet wird trotzdem nichts
        static string adresse;

        // Die Adresse, an die gesendet wird. "": keine beigelegt, oder keine mit https.
        public static string Adresse { get { return adresse ?? (adresse = AdresseLesen()); } }
        public static bool Bereit { get { return Vorfuehren || Adresse != ""; } }

        static string AdresseLesen()
        {
            try
            {
                using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("feedback-address.txt"))
                {
                    if (s == null) return "";
                    using (var r = new StreamReader(s, Encoding.UTF8)) { string t = r.ReadToEnd().Trim(); Uri u; return Uri.TryCreate(t, UriKind.Absolute, out u) && u.Scheme == Uri.UriSchemeHttps ? t : ""; }
                }
            }
            catch (Exception e) { Steuerung.Protokoll(e); return ""; }
        }

        // Die Nachricht als JSON. Erwaehnungen sind abgeschaltet, damit ein Text niemanden anpingen kann.
        public static string Nachricht(string text, string kontakt)
        {
            string mixer = Assembly.GetExecutingAssembly().GetName().Version.ToString(2) + " · " + Texte.Codes[Texte.Nr];
            return "{\"username\":\"Mixer for SteelSeries Sonar\",\"allowed_mentions\":{\"parse\":[]},\"embeds\":[{\"title\":\"Idea or problem\",\"color\":4939999,\"description\":" + J(Kurz(text, Laenge))
                + ",\"fields\":[{\"name\":\"Reply to\",\"value\":" + J(kontakt == "" ? "–" : Kurz(kontakt, KontaktLaenge)) + ",\"inline\":true},{\"name\":\"Mixer\",\"value\":" + J(mixer) + ",\"inline\":true}]}]}";
        }

        // Schickt die Nachricht ab. Laeuft neben der Oberflaeche und wirft, wenn sie nicht angenommen wurde.
        public static void Senden(string json)
        {
            var b = Encoding.UTF8.GetBytes(json); var r = (HttpWebRequest)WebRequest.Create(Adresse);
            r.Method = "POST"; r.ContentType = "application/json"; r.UserAgent = "SonarMixer"; r.Timeout = 10000; r.ReadWriteTimeout = 10000; r.AllowAutoRedirect = false; r.ContentLength = b.Length;
            using (var s = r.GetRequestStream()) s.Write(b, 0, b.Length);
            using (var a = (HttpWebResponse)r.GetResponse()) { int c = (int)a.StatusCode; if (c < 200 || c > 299) throw new WebException("HTTP " + c); }
        }

        static string Kurz(string s, int n) { if (s.Length <= n) return s; if (char.IsHighSurrogate(s[n - 1])) n--; return s.Substring(0, n); }

        // Ein Text als JSON-Zeichenkette
        static string J(string s)
        {
            var b = new StringBuilder("\"");
            foreach (char c in s)
            {
                if (c == '"' || c == '\\') b.Append('\\').Append(c);
                else if (c == '\n') b.Append("\\n");
                else if (c == '\t') b.Append("\\t");
                else if (c == '\r') { }
                else if (c < ' ') b.Append("\\u").Append(((int)c).ToString("x4"));
                else b.Append(c);
            }
            return b.Append('"').ToString();
        }
    }

    // Die Seite "Idee oder Problem". Sie liegt ueber den Einstellungen; der Pfeil und Esc fuehren dorthin zurueck.
    // Was jemand angefangen hat zu schreiben, bleibt stehen, bis es gesendet ist, auch wenn das Fenster zwischendurch zugeht.
    sealed partial class Steuerung
    {
        FrameworkElement rueckmeldung; TextBox rueckText, rueckKontakt; TextBlock rueckStatus; Button rueckSenden; bool postLaeuft; string postStand = ""; DateTime postWieder = DateTime.MinValue;
        Grid angekommen; FrameworkElement angekommenText; Flieger flieger; Konfetti angekommenPapier; readonly Stopwatch flugUhr = new Stopwatch(); bool postGesehen; const double FlugEnde = 2900;

        void RueckmeldungBauen()
        {
            rueckmeldung = F<FrameworkElement>("Rueckmeldung"); rueckText = F<TextBox>("RueckText"); rueckKontakt = F<TextBox>("RueckKontakt"); rueckStatus = F<TextBlock>("RueckStatus"); rueckSenden = F<Button>("RueckSenden");
            angekommen = F<Grid>("Angekommen"); angekommenText = F<FrameworkElement>("AngekommenText"); flieger = F<Flieger>("Flieger"); angekommenPapier = F<Konfetti>("AngekommenPapier");
            angekommen.MouseLeftButtonDown += (o, e) => { FlugEnden(); rueckText.Focus(); };
            rueckText.MaxLength = Post.Laenge; rueckKontakt.MaxLength = Post.KontaktLaenge;
            F<Button>("RueckKnopf").Click += (o, e) => Rueckmeldung(true); F<Button>("RueckmeldungZu").Click += (o, e) => Rueckmeldung(false);
            rueckText.TextChanged += (o, e) => PostStand(postLaeuft ? postStand : "");
            // Im grossen Feld macht Enter eine neue Zeile, Strg+Enter sendet. Im kleinen sendet Enter. Esc fuehrt aus beiden zurueck.
            KeyEventHandler tasten = (o, e) =>
            {
                if (e.Key == Key.Escape) { e.Handled = true; Rueckmeldung(false); }
                else if (e.Key == Key.Enter && (o == rueckKontakt || Keyboard.Modifiers == ModifierKeys.Control)) { e.Handled = true; PostSenden(); }
            };
            rueckText.PreviewKeyDown += tasten; rueckKontakt.PreviewKeyDown += tasten; rueckSenden.Click += (o, e) => PostSenden();
            Texte.StaticPropertyChanged += (o, e) => PostStand(postStand); PostStand("");
        }

        void Rueckmeldung(bool auf)
        {
            if (auf == (rueckmeldung.Visibility == Visibility.Visible)) return;
            TastenWarten(false); Aufklappen(null); rueckmeldung.Visibility = auf ? Visibility.Visible : Visibility.Collapsed;
            if (!auf) { FlugEnden(); wurzel.Focus(); return; }
            if (postStand == "ok" && postGesehen) PostStand(""); postGesehen = true; rueckText.Focus();
        }

        // Was unter den Feldern steht und ob der Knopf zu druecken ist. "": der Hinweis, was gesendet wird.
        void PostStand(string s)
        {
            bool neu = s != postStand; postStand = s; bool ohne = !Post.Bereit;
            rueckStatus.Text = ohne ? Texte.RueckOhne : s == "sendet" ? Texte.RueckSendet : s == "ok" ? Texte.RueckDanke : s == "fehler" ? Texte.RueckFehler : s == "warten" ? Texte.RueckWarten : Texte.RueckHinweis;
            rueckStatus.SetResourceReference(TextBlock.ForegroundProperty, ohne || s == "fehler" || s == "warten" ? "fOrange" : s == "ok" ? "fGruen" : "fLeise");
            rueckSenden.IsEnabled = !ohne && !postLaeuft && rueckText.Text.Trim().Length >= Post.Mindestens;
            if (neu && s != "") { var p = UIElementAutomationPeer.FromElement(rueckStatus); if (p != null) p.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged); }       // Vorleseprogramme sagen es an
        }

        async void PostSenden()
        {
            string text = rueckText.Text.Trim(), kontakt = rueckKontakt.Text.Trim();
            if (postLaeuft || text.Length < Post.Mindestens || Post.Adresse == "") return;
            if (DateTime.UtcNow < postWieder) { PostStand("warten"); return; }
            postLaeuft = true; PostStand("sendet"); string json = Post.Nachricht(text, kontakt), ergebnis = "ok";
            try { await Task.Run(() => Post.Senden(json)); }
            catch (WebException e) { var a = e.Response as HttpWebResponse; ergebnis = a != null && (int)a.StatusCode == 429 ? "warten" : "fehler"; if (a != null) a.Close(); Protokoll(e); }
            catch (Exception e) { ergebnis = "fehler"; Protokoll(e); }
            postLaeuft = false;
            if (ergebnis == "ok") { postWieder = DateTime.UtcNow.AddSeconds(30); rueckText.Clear(); }       // was im Feld fuer die Antwort steht, bleibt: vielleicht kommt noch etwas nach
            PostStand(ergebnis); postGesehen = offen && rueckmeldung.IsVisible;       // war die Seite schon zu, steht das Danke beim naechsten Oeffnen da
            if (ergebnis == "ok" && postGesehen) FlugStarten();
        }

        // ---- Der Papierflieger. Er fliegt erst, wenn die Nachricht wirklich angekommen ist.
        void FlugStarten()
        {
            FlugEnden(); wurzel.Focus(); FlugZeigen(Bewegt ? 0 : Flieger.Fertig); if (!Bewegt) angekommenPapier.Zeit = -1;
            angekommen.Visibility = Visibility.Visible; flugUhr.Restart(); CompositionTarget.Rendering += FlugTakt;
        }
        void FlugTakt(object o, EventArgs e)
        {
            double t = flugUhr.Elapsed.TotalMilliseconds; if (t >= FlugEnde) { FlugEnden(); if (rueckmeldung.IsVisible) rueckText.Focus(); return; }
            if (Bewegt) FlugZeigen(t);
        }
        void FlugZeigen(double t)
        {
            flieger.Zeit = t; angekommenPapier.Zeit = t - Flieger.Knall; angekommenText.Opacity = Verlauf.Raus(t, Flieger.Knall + 120, Flieger.Knall + 420);
            angekommen.Opacity = Verlauf.Raus(t, 0, 140) * (1 - Verlauf.Teil(t, FlugEnde - 200, FlugEnde));
        }
        void FlugEnden() { CompositionTarget.Rendering -= FlugTakt; flugUhr.Stop(); angekommen.Visibility = Visibility.Collapsed; }

        public void FlugBild(string datei, double mal, double t) { Einstellungen(true); Rueckmeldung(true); angekommen.Visibility = Visibility.Visible; FlugZeigen(t); Bild(datei, "", -1, mal); }
        public void RueckmeldungBild(string datei, double mal, string text) { Einstellungen(true); Rueckmeldung(true); rueckText.Text = text; Bild(datei, "", -1, mal); }
    }
}
