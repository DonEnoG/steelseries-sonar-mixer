// Mixer for SteelSeries Sonar: die Bildchen vor den Voreinstellungen.
//
// Der Mixer zeigt vor jeder Voreinstellung dasselbe Bildchen wie SteelSeries, damit beide Fenster gleich aussehen. Sonar nennt davon nur den Namen: "sonar.svg"
// ist das Zeichen aller mitgelieferten Voreinstellungen, "12.svg" eines, das sich jemand fuer eine eigene ausgesucht hat. Die Zeichnungen gehoeren SteelSeries
// und stecken im SteelSeries GG, das auf diesem PC installiert ist. Von dort liest der Mixer sie beim ersten Mal aus und merkt sie sich in einer kleinen Datei:
// %LOCALAPPDATA%\SonarMixer\preset-icons.txt. Dem Projekt und der exe liegt keines dieser Bildchen bei.
// Sind sie dort nicht zu finden, steht auf der Kachel der erste Buchstabe des Namens (Kachel in Programm.cs).
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Media;

namespace SonarMixer
{
    // Was auf einer Kachel steht: die Farbe, und darauf entweder die Zeichnung von SteelSeries oder ein Buchstabe.
    struct Kachelbild { public Brush Farbe; public Geometry Bild; public string Kurz; }

    static class Profilbilder
    {
        static readonly Dictionary<string, Kachelbild> echte = new Dictionary<string, Kachelbild>();          // fertig gezeichnet, nach dem Namen des Bildchens. Nur von der Oberflaeche benutzt
        static readonly HashSet<string> kaputt = new HashSet<string>();          // Bildchen, die sich nicht zeichnen liessen. Auch nur von der Oberflaeche benutzt
        static readonly object schloss = new object();
        static volatile Dictionary<string, string[]> roh;          // Name -> Name, Farbe, Pfade. null: noch nicht nachgesehen. Wird fertig gefuellt hingestellt und danach nie mehr geaendert

        public static bool Vorhanden { get { var r = roh; return r != null && r.Count > 0; } }

        // Farbe und Zeichnung fuer eine Voreinstellung, genau wie in SteelSeries. null: keine gewaehlt.
        // Kennt SteelSeries den Namen des Bildchens nicht, kommt wie dort das Zeichen von Sonar. Ohne die Bildchen von SteelSeries: der erste Buchstabe.
        const string Allgemein = "sonar.svg";
        public static Kachelbild Fuer(Profil p)
        {
            Kachelbild b;
            if (p == null) return new Kachelbild { Farbe = Kachel.Leer, Kurz = Kachel.Strich };
            if (Echtes(p.Bild ?? "", out b) || Echtes(Allgemein, out b)) return b;
            return new Kachelbild { Farbe = Kachel.Fuer(p.Name), Kurz = Kachel.Kurz(p.Name) };
        }

        static bool Echtes(string name, out Kachelbild b)
        {
            if (echte.TryGetValue(name, out b)) return true;
            var r = roh; string[] t;
            if (r == null || kaputt.Contains(name) || !r.TryGetValue(name, out t)) return false;
            try { b = new Kachelbild { Farbe = Farbe.Von(t[1]), Bild = Zeichen.G(t.Skip(2).ToArray()), Kurz = "" }; }
            catch (Exception e) { Steuerung.Protokoll(e); kaputt.Add(name); return false; }
            echte[name] = b; return true;
        }

        // ---- Die Bildchen von SteelSeries

        static string Archiv { get { return Path.Combine(Path.GetDirectoryName(Steuerung.SteelSeriesProgramm), @"resources\app.asar"); } }
        static string Merkdatei { get { return Steuerung.Ablage("preset-icons.txt"); } }

        // Laeuft neben der Oberflaeche, mit dem ersten Lesen aus Sonar. Jeder weitere Aufruf kostet nichts.
        // Die Merkdatei gilt, solange das Archiv von SteelSeries dieselbe Groesse und dasselbe Datum hat. Nach einem Update von SteelSeries wird neu gelesen.
        public static void Laden()
        {
            if (roh != null) return;
            lock (schloss)
            {
                if (roh != null) return;
                var neu = new Dictionary<string, string[]>();
                try
                {
                    var a = new FileInfo(Archiv);
                    if (a.Exists)
                    {
                        string marke = "1|" + a.Length + "|" + a.LastWriteTimeUtc.Ticks; string[] z = null;
                        try { if (File.Exists(Merkdatei)) z = File.ReadAllLines(Merkdatei); } catch (IOException) { }
                        if (z == null || z.Length == 0 || z[0] != marke)
                        {
                            z = new[] { marke }.Concat(AusArchiv(a.FullName)).ToArray();
                            try { Directory.CreateDirectory(Path.GetDirectoryName(Merkdatei)); File.WriteAllLines(Merkdatei, z); } catch (IOException) { } catch (UnauthorizedAccessException) { }
                        }
                        var gut = new Regex(@"^[\w.-]{1,40}\|#[0-9A-Fa-f]{6}(\|F[01] [MLHVCSQTAZmlhvcsqtaz0-9eE+., -]+)+$", RegexOptions.CultureInvariant);
                        foreach (var x in z.Skip(1)) if (gut.IsMatch(x)) { var t = x.Split('|'); neu[t[0]] = t; }
                    }
                }
                catch (Exception e) { Steuerung.Protokoll(e); }
                roh = neu;
            }
        }

        // app.asar ist ein Archiv: vorn ein Verzeichnis als JSON, dahinter alle Dateien am Stueck. Die Bildchen stehen als Zeichenanweisungen in einem Skript der Oberflaeche.
        // Gelesen wird nur das Verzeichnis und dieses eine Skript, geaendert wird nichts.
        static List<string> AusArchiv(string datei)
        {
            using (var f = new FileStream(datei, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            {
                var k = Lies(f, 0, 16); int kopf = BitConverter.ToInt32(k, 4), laenge = BitConverter.ToInt32(k, 12);
                if (kopf <= 0 || laenge <= 0 || laenge > 16 << 20) return new List<string>();
                var skripte = new List<Tuple<string, long, int>>(); Sammeln(JsonLeser.Lesen(Encoding.UTF8.GetString(Lies(f, 16, laenge))) as Dictionary<string, object>, "", skripte);
                foreach (var s in skripte.OrderBy(x => x.Item1 == "render/index.js" ? 0 : 1).ThenByDescending(x => x.Item3).Take(6))
                {
                    var l = AusSkript(Encoding.UTF8.GetString(Lies(f, 8 + kopf + s.Item2, s.Item3))); if (l.Count > 0) return l;
                }
            }
            return new List<string>();
        }

        static byte[] Lies(Stream f, long ab, int n) { var b = new byte[n]; f.Position = ab; for (int i = 0, m; i < n; i += m) { m = f.Read(b, i, n - i); if (m <= 0) throw new EndOfStreamException(); } return b; }

        static void Sammeln(Dictionary<string, object> ordner, string pfad, List<Tuple<string, long, int>> l)
        {
            object o; if (ordner == null || !ordner.TryGetValue("files", out o) || !(o is Dictionary<string, object>)) return;
            foreach (var e in (Dictionary<string, object>)o)
            {
                var d = e.Value as Dictionary<string, object>; if (d == null) continue;
                if (d.ContainsKey("files")) { Sammeln(d, pfad + e.Key + "/", l); continue; }
                object g, a; long ab;
                if (e.Key.EndsWith(".js", StringComparison.OrdinalIgnoreCase) && d.TryGetValue("size", out g) && g is double && (double)g >= 100000 && (double)g <= 32 << 20
                    && d.TryGetValue("offset", out a) && long.TryParse(a as string, out ab)) l.Add(Tuple.Create(pfad + e.Key, ab, (int)(double)g));
            }
        }

        // Im Skript steht eine Liste: {id:"12.svg",color:"#E6704B",image: ... "path",{d:"M15.2 1.36C..."} ...}. Daraus wird je Bildchen eine Zeile: Name|Farbe|Pfad|Pfad.
        // F0 und F1 vor einem Pfad sagen, wie sich ueberlappende Teile fuellen.
        static List<string> AusSkript(string js)
        {
            var l = new List<string>(); var form = new Regex("\"path\",\\{([^{}]*)\\}", RegexOptions.CultureInvariant); var weg = new Regex("(?:^|,)d:\"([MLHVCSQTAZmlhvcsqtaz0-9eE+., -]+)\"", RegexOptions.CultureInvariant);
            var m = Regex.Matches(js, "\\{id:\"([\\w.-]{1,40}\\.svg)\",color:\"(#[0-9A-Fa-f]{6})\"", RegexOptions.CultureInvariant);
            for (int i = 0; i < m.Count; i++)
            {
                int von = m[i].Index, bis = Math.Min(i + 1 < m.Count ? m[i + 1].Index : js.Length, von + 40000), zu = js.IndexOf(']', von); if (zu >= 0 && zu < bis) bis = zu;
                var z = new StringBuilder(m[i].Groups[1].Value + "|" + m[i].Groups[2].Value); int n = 0;
                foreach (Match p in form.Matches(js.Substring(von, bis - von)))
                {
                    var w = weg.Match(p.Groups[1].Value); if (!w.Success) continue;
                    z.Append(p.Groups[1].Value.Contains("fillRule:\"evenodd\"") ? "|F0 " : "|F1 ").Append(w.Groups[1].Value); n++;
                }
                if (n > 0) l.Add(z.ToString());
            }
            return l;
        }
    }
}
