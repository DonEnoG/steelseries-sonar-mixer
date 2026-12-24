// Mixer for SteelSeries Sonar: lauter als 100 %, fuer jedes Ausgabegeraet einzeln.
//
// Manche Kopfhoerer sind auch bei voller Windows-Lautstaerke zu leise, und bei 100 % hoert Windows auf. Sonar hat in jedem Kanal selbst einen Verstaerker, den auch
// seine Voreinstellungen benutzen. Mit dem geht es hier weiter, bis 200 %: das sind 10 dB und klingt etwa doppelt so laut. Bei Game, Medien und Aux sitzt dahinter
// Sonars Begrenzer. Leises wird deutlich lauter, und was schon ganz oben ist, bleibt dort, statt zu kratzen.
//
// Gemerkt wird je Geraet nur, wie weit es ueber 100 % liegt. Was ein Kanal bekommt, wird jedes Mal neu ausgerechnet: das, was die Voreinstellung in Sonar vorgibt, plus das,
// was zu dem Geraet gehoert, auf dem der Kanal gerade laeuft. Stellt Sonar etwas um (Geraet, Voreinstellung, Neustart), meldet sich die Wache unten, und es wird nachgezogen.
// Solange kein Geraet ueber 100 % steht, tut dieser Teil gar nichts. Beim Beenden bekommt Sonar seine eigenen Werte zurueck.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Win32;
using Microsoft.Win32.SafeHandles;

namespace SonarMixer
{
    public static class Lauter
    {
        public const int Hoechstens = 200;

        // So heissen die Kanaele bei Sonars Verstaerker, in derselben Reihenfolge wie in Sonar.Kanaele, und so der Wert, der verstellt wird.
        // Im Chat gibt es keinen Verstaerker in Dezibel, sondern einen Faktor (1 = unveraendert), mit dem Sonar sonst bei ChatMix den Chat leiser macht.
        static readonly string[] Kanal = { "Game", "ChatRender", "Media", "Aux" }, Wertname = { "kSet_GeneralGainDB", "kSet_CaptureChatMixGainLin", "kSet_GeneralGainDB", "kSet_GeneralGainDB" };
        static readonly int[] nummer = { 169, 184, 169, 169 };
        const int Chat = 1; const double DbHoechstens = 12;                                // weiter geht der Verstaerker in Sonar nicht
        static string Ablage(int i) { return @"SOFTWARE\SteelSeries ApS\Sonar.APO\" + Kanal[i] + @"\Settings\GlobalControl\Store"; }

        // Gibt es das alles auf diesem PC? Wenn nicht, zeigt der Mixer kein Plus, und bei 100 % ist Schluss wie in Windows.
        static bool da, vorfuehren;
        public static bool Moeglich
        {
            get
            {
                if (!da) using (var k = Registry.LocalMachine.OpenSubKey(Ablage(0))) using (var s = Registry.ClassesRoot.OpenSubKey(@"CLSID\{" + typeof(SonarVerstaerker).GUID + @"}\InprocServer32")) da = k != null && s != null;
                return da || vorfuehren;
            }
        }

        // ---- Was gemerkt wird: Geraet -> Prozent ueber 100. In settings.txt steht das als "louder={Geraet}+50 {anderes Geraet}+20".

        static readonly Dictionary<string, int> mehr = Lesen();
        static Dictionary<string, int> Lesen()
        {
            var d = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (var t in Merkzettel.Holen("louder").Split(' ')) { int i = t.LastIndexOf('+'), n; if (i > 0 && int.TryParse(t.Substring(i + 1), out n) && n > 0) d[t.Substring(0, i)] = Math.Min(n, Hoechstens - 100); }
            return d;
        }
        static int Mehr(string id) { int n; lock (mehr) return mehr.TryGetValue(id, out n) ? n : 0; }
        static void Merken(string id, int n)
        {
            lock (mehr) { if (n > 0) mehr[id] = n; else mehr.Remove(id); if (!vorfuehren) Merkzettel.Setzen("louder", string.Join(" ", mehr.Select(p => p.Key + "+" + p.Value))); }
        }
        internal static void Zeigen(string id, int n) { vorfuehren = true; Merken(id, n); }          // nur fuer die Bilder der Beschreibung

        // Die Zahl neben dem Geraet: seine Lautstaerke in Windows, und darueber hinaus das, was hier gemerkt ist.
        public static int Prozent(Geraet g) { return (int)Math.Round(g.Laut * (100 + (Moeglich ? Mehr(g.Id) : 0))); }

        // Bis 100 stellt Windows die Lautstaerke, darueber steht Windows auf 100 und Sonar macht weiter. Was leiser wird, kommt zuerst, dann ist es dazwischen nie zu laut.
        public static void Setzen(string id, int prozent)
        {
            int alt = Mehr(id), neu = Math.Max(0, Math.Min(Hoechstens, prozent) - 100);
            if (neu >= alt) WinTon.LautSetzen(id, prozent / 100.0);
            if (neu != alt) { Merken(id, neu); try { Nachziehen(null); } catch (Exception) { Merken(id, alt); throw; } }
            if (neu < alt) WinTon.LautSetzen(id, prozent / 100.0);
        }

        // ---- Die vier Kanaele einstellen

        static readonly object schloss = new object(); static bool laeuft;
        static readonly double[] grund = { 0, 1, 0, 0 }, gestellt = { double.NaN, double.NaN, double.NaN, double.NaN };       // was Sonar selbst vorgibt, und was hier zuletzt gestellt wurde (NaN: nichts)
        static readonly bool[] gemeldet = new bool[4];
        static bool Gleich(double a, double b) { return Math.Abs(a - b) < .003; }

        // Stellt jeden Kanal auf das, was zu seinem Geraet gehoert. Passt schon alles, wird nichts angefasst.
        // ziel: gleich ziehen alle Kanaele auf dieses Geraet um. Dann wird jetzt nur leiser gestellt, was dort zu laut waere.
        static void Nachziehen(string ziel)
        {
            lock (schloss)
            {
                bool keins; lock (mehr) keins = mehr.Count == 0;
                if (!laeuft || keins && gestellt.All(double.IsNaN) || !Moeglich) return;
                Wachen(); var geraet = Sonar.Lage(grund); int fertig = 0; Exception fehler = null;
                for (int i = 0; i < Kanal.Length; i++)
                {
                    double ist = Wert(i), db = 10 * Math.Log(1 + Mehr(ziel ?? geraet[i]) / 100.0, 2);
                    if (i == Chat && !Gleich(ist, gestellt[i])) grund[i] = Math.Min(1, ist);                 // ChatMix macht nur leiser. Steht dort mehr als 1, ist es ein Rest von hier
                    double soll = i == Chat ? grund[i] * Math.Pow(10, db / 20) : Math.Min(DbHoechstens, grund[i] + db);
                    if (soll > ist && (ziel != null || db == 0 && double.IsNaN(gestellt[i]))) continue;       // Kanaele ohne Mehr werden nie lauter gestellt. Leiser schon: das ist dann ein Rest vom letzten Mal, etwa nach einem Stromausfall
                    try { if (!Gleich(ist, soll)) Stellen(i, soll); gestellt[i] = db > 0 ? soll : double.NaN; fertig++; }
                    catch (Exception e) { fehler = e; if (!gemeldet[i]) { gemeldet[i] = true; Steuerung.Protokoll(e); } }       // einer klappt nicht: die anderen trotzdem
                }
                if (fehler != null && fertig == 0) throw fehler;
            }
        }

        // Alle Kanaele auf ein anderes Geraet umstellen: erst leiser, dann der Wechsel, dann lauter. So ist es auf keinem der beiden einen Moment lang zu laut.
        // Klappt es mit der Lautstaerke nicht, wechselt das Geraet trotzdem.
        public static void Umziehen(string ziel, Action wechsel)
        {
            lock (schloss) { Versuchen(ziel); try { wechsel(); } finally { Versuchen(null); } }
        }
        static void Versuchen(string ziel) { try { Nachziehen(ziel); } catch (Exception e) { Steuerung.Protokoll(e); if (ziel == null) spaeter.Change(5000, Timeout.Infinite); } }

        public static void Start() { laeuft = true; Wecken(); }

        // Beim Beenden: Sonar bekommt zurueck, was seine Voreinstellungen vorgeben. Hat Sonar inzwischen selbst etwas anderes eingestellt, bleibt es dabei.
        public static void Ende()
        {
            try { Task.Run(() => { lock (schloss) { laeuft = false; for (int i = 0; i < Kanal.Length; i++) if (Gleich(Wert(i), gestellt[i])) Stellen(i, grund[i]); } }).Wait(2000); }
            catch (Exception e) { Steuerung.Protokoll(e.InnerException ?? e); }
        }

        // ---- Sonars Verstaerker
        //
        // Angesprochen wird er ueber die Schnittstelle, die SteelSeries dafuer in Windows eintraegt. Nur in die Registry zu schreiben reicht nicht, davon merkt der laufende Ton nichts.
        // Jeder Wert hat dort eine Nummer und einen Namen. Bevor etwas verstellt wird, wird nach dem Namen gefragt. Hat ein Update die Nummern verschoben, wird der richtige gesucht.

        static readonly IWert[] offen = new IWert[4]; static readonly object[][] halten = new object[4][];

        static IWert Oeffnen(int i)
        {
            if (offen[i] != null) return offen[i];
            var v = (IVerstaerker)new SonarVerstaerker(); IWerte alle; IWert w;
            v.InitializeEx("SteelSeries ApS", "Sonar.APO", Kanal[i]); v.OpenStore(out alle); halten[i] = new object[] { v, alle };
            for (int n = -1; n < 500; n++) if (Heisst(alle, n < 0 ? nummer[i] : n, Wertname[i], out w)) { if (n >= 0) nummer[i] = n; return offen[i] = w; }       // bleibt offen: das Oeffnen dauert 50 ms, das Stellen danach keine einzige
            throw new SonarFehlt(Grund.Fehler, Wertname[i] + " not found");
        }
        static bool Heisst(IWerte alle, int n, string name, out IWert w)
        {
            w = null; string s; try { alle.OpenSetting(n, out w); w.GetName(out s); } catch (Exception) { return false; }          // diese Nummer gibt es nicht, oder sie ist gesperrt
            return s == name;
        }

        static void Stellen(int i, double wert)
        {
            for (int versuch = 0; ; versuch++)
                try { Oeffnen(i).SetFloatSetting((float)wert); if (Gleich(Wert(i), wert)) return; throw new SonarFehlt(Grund.Fehler, "stays at " + Wert(i)); }
                catch (Exception e) { offen[i] = null; if (versuch > 0) throw new SonarFehlt(Grund.Fehler, "gain " + Kanal[i] + ": " + e.Message); }       // nach einem Update von SteelSeries ist der alte Zugang tot: einmal frisch holen
        }

        static double Wert(int i)
        {
            using (var k = Registry.LocalMachine.OpenSubKey(Ablage(i))) { object v = k == null ? null : k.GetValue(Wertname[i]); return v is int ? BitConverter.ToSingle(BitConverter.GetBytes((int)v), 0) : i == Chat ? 1 : 0; }
        }

        // ---- Die Wache: Windows weckt den Mixer, sobald Sonar in einem der vier Kanaele etwas umstellt. Bis dahin kostet sie nichts.

        [DllImport("advapi32.dll")] static extern int RegNotifyChangeKeyValue(SafeRegistryHandle k, bool darunter, int was, SafeWaitHandle e, bool nebenher);
        static bool Scharf(RegistryKey k, AutoResetEvent e) { return RegNotifyChangeKeyValue(k.Handle, false, 0x10000004, e.SafeWaitHandle, true) == 0; }

        static readonly bool[] bewacht = new bool[4]; static readonly Timer spaeter = new Timer(o => Nachsehen());
        static int blicke, fehlschlag, anzahl; static DateTime seit, ruheBis;

        static void Wachen()
        {
            for (int i = 0; i < Kanal.Length; i++)
            {
                if (bewacht[i]) continue;
                var k = Registry.LocalMachine.OpenSubKey(Ablage(i)); if (k == null) continue;
                var e = new AutoResetEvent(false); int nr = i; if (!(bewacht[i] = Scharf(k, e))) { k.Dispose(); continue; }
                ThreadPool.RegisterWaitForSingleObject(e, (o, t) => { bewacht[nr] = Scharf(k, e); Wecken(); }, null, -1, false);       // nicht mehr scharf: der Kanal wurde geloescht, etwa bei einem Update. Beim naechsten Nachsehen wird er neu gesucht
            }
        }

        // Sonar schreibt oft vieles auf einmal. Deshalb kurz abwarten, dann nachsehen, und etwas spaeter noch einmal, falls Sonar selbst noch nicht so weit war.
        public static void Wecken() { if (DateTime.UtcNow < ruheBis) return; blicke = 2; fehlschlag = 0; spaeter.Change(60, Timeout.Infinite); }

        static void Nachsehen()
        {
            if (DateTime.UtcNow - seit > TimeSpan.FromSeconds(10)) { seit = DateTime.UtcNow; anzahl = 0; }
            if (++anzahl > 60) { ruheBis = DateTime.UtcNow.AddSeconds(20); spaeter.Change(21000, Timeout.Infinite); return; }       // da stellt noch jemand dauernd dasselbe um: nicht dagegen anarbeiten
            try { Nachziehen(null); if (--blicke > 0) spaeter.Change(1500, Timeout.Infinite); }
            catch (Exception e)
            {
                var f = e as SonarFehlt; if (f == null || f.Grund == Grund.Fehler) Steuerung.Protokoll(e);
                if (++fehlschlag <= 60) spaeter.Change(5000, Timeout.Infinite);                              // SteelSeries startet gerade erst: bis zu fuenf Minuten lang alle fuenf Sekunden
            }
        }
    }

    // Die Schnittstelle von Sonars Verstaerker. Gebraucht werden nur diese vier Aufrufe, der Rest haelt nur den Platz frei.
    [ComImport, Guid("DEA05346-7BE3-4DB0-AE9F-14423648EA7B")] class SonarVerstaerker { }

    [ComImport, Guid("40076C40-0E9C-4D14-9CF6-34839A766B8A"), InterfaceType(ComInterfaceType.InterfaceIsDual)]
    interface IVerstaerker
    {
        void A1(); void A2(); void A3(); void A4(); void A5(); void A6(); void A7(); void A8(); void A9(); void A10(); void A11(); void A12(); void A13();
        void OpenStore([MarshalAs(UnmanagedType.Interface)] out IWerte alle);
        void B1(); void B2(); void B3(); void B4(); void B5(); void B6(); void B7(); void B8(); void B9(); void B10(); void B11(); void B12(); void B13(); void B14(); void B15(); void B16(); void B17(); void B18(); void B19(); void B20(); void B21();
        void InitializeEx([MarshalAs(UnmanagedType.BStr)] string firma, [MarshalAs(UnmanagedType.BStr)] string produkt, [MarshalAs(UnmanagedType.BStr)] string kanal);
    }
    [ComImport, Guid("1191FCBC-AD6E-4991-992C-CA966DF163BC"), InterfaceType(ComInterfaceType.InterfaceIsDual)]
    interface IWerte { void A1(); void A2(); void OpenSetting(int nummer, [MarshalAs(UnmanagedType.Interface)] out IWert w); }

    [ComImport, Guid("A108D082-10D7-11E4-9191-0800200C9A66"), InterfaceType(ComInterfaceType.InterfaceIsDual)]
    interface IWert
    {
        void A1(); void A2(); void A3(); void A4(); void A5(); void A6();
        void GetName([MarshalAs(UnmanagedType.BStr)] out string name);
        void B1(); void B2(); void B3(); void B4(); void B5(); void B6(); void B7(); void B8(); void B9(); void B10(); void B11(); void B12(); void B13();
        void SetFloatSetting(float wert);
    }
}
