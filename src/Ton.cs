// Mixer for SteelSeries Sonar: alles, was mit Ton zu tun hat. Windows-Geraete lesen, SteelSeries Sonar lesen und umstellen.
// Spricht nur mit diesem PC (127.0.0.1), nie mit dem Internet.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.WebSockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Win32;

namespace SonarMixer
{
    // ---------------------------------------------------------------- Daten

    public enum Grund { Aus, Startet, SonarAus, Streamer, Fehler }

    public sealed class SonarFehlt : Exception
    {
        public readonly Grund Grund;
        public SonarFehlt(Grund g, string text = "") : base(text) { Grund = g; }
    }

    public sealed class Geraet
    {
        public string Id = "", Name = "", Detail = "";
        public int Form;              // 1 Lautsprecher, 3 Kopfhoerer, 4 Mikrofon, 5 Headset
        public bool Aktiv = true, Eigen;     // Eigen: jemand hat ihm in Windows einen eigenen Namen gegeben
        public double Laut = -1;     // Windows-Lautstaerke 0 bis 1, nur beim gewaehlten Geraet gelesen
        public string Voll { get { return Detail == "" ? Name : Name + " (" + Detail + ")"; } }
    }

    public sealed class Profil { public string Id = "", Name = "", Bild = ""; public bool Favorit; public int Platz; }       // Bild: der Name des Bildchens in Sonar, etwa "12.svg"

    public sealed class Lautstand
    {
        public double Master = 1, Mikro = 1; public bool MasterStumm, MikroStumm;
        public double[] Kanal = { 1, 1, 1, 1 };                                       // Game, Chat, Medien, Aux, einzeln
    }

    public sealed class Stand
    {
        public Dictionary<string, string> Wege = new Dictionary<string, string>();   // game, chat, media, aux, mic -> Geraete-ID
        public Lautstand Ton = new Lautstand();
        public List<Profil> Profile = new List<Profil>();
        public string ProfilId = "";
        public List<Geraet> Ausgaenge = new List<Geraet>(), Eingaenge = new List<Geraet>();
    }

    // ---------------------------------------------------------------- SteelSeries Sonar

    public static class Sonar
    {
        public static readonly string[] Kanaele = { "game", "chat", "media", "aux" };
        // In dieser Datei hinterlegt SteelSeries GG bei jedem Start, unter welcher Adresse es auf diesem PC zu erreichen ist. Der zweite Ort ist der aeltere.
        static readonly string[] KernDateien = { @"SteelSeries\GG\coreProps.json", @"SteelSeries\SteelSeries Engine 3\coreProps.json" };

        static string basis;
        static readonly object schloss = new object();
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        static Sonar() { ServicePointManager.DefaultConnectionLimit = 8; }

        static object Json(string text) { return JsonLeser.Lesen(text); }
        static Dictionary<string, object> Obj(object o) { return o as Dictionary<string, object> ?? new Dictionary<string, object>(); }
        static object[] Feld(object o) { return o as object[] ?? new object[0]; }
        static object Wert(Dictionary<string, object> d, string k) { object v; return d.TryGetValue(k, out v) ? v : null; }
        static string Text(Dictionary<string, object> d, string k) { return Wert(d, k) as string ?? ""; }
        static bool Ja(Dictionary<string, object> d, string k) { return Wert(d, k) is bool && (bool)Wert(d, k); }
        static double Zahl(Dictionary<string, object> d, string k) { object v = Wert(d, k); return v == null || v is string ? 0 : Convert.ToDouble(v, Inv); }

        static string Ruf(string art, string url, int ms, string daten = null)
        {
            var r = (HttpWebRequest)WebRequest.Create(url);
            if (!r.RequestUri.IsLoopback) throw new SonarFehlt(Grund.Fehler, "not a local address");
            r.Method = art; r.Proxy = null; r.Timeout = ms; r.ReadWriteTimeout = ms;
            r.ServicePoint.Expect100Continue = false; r.ServicePoint.UseNagleAlgorithm = false;
            // SteelSeries stellt sich sein Zertifikat selbst aus. Das ist nur fuer 127.0.0.1 in Ordnung, und nur dorthin geht der Ruf.
            if (r.RequestUri.Scheme == "https") r.ServerCertificateValidationCallback = (s, c, k, f) => true;
            if (daten != null) { var b = Encoding.UTF8.GetBytes(daten); r.ContentType = "application/json"; r.ContentLength = b.Length; using (var s = r.GetRequestStream()) s.Write(b, 0, b.Length); }
            else if (art != "GET") r.ContentLength = 0;
            using (var a = (HttpWebResponse)r.GetResponse())
            using (var l = new StreamReader(a.GetResponseStream(), Encoding.UTF8)) return l.ReadToEnd();
        }

        static string Zentrale()
        {
            string daten = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
            foreach (var d in KernDateien)
            {
                try { string gg = Text(Obj(Json(File.ReadAllText(Path.Combine(daten, d)))), "ggEncryptedAddress"); if (gg != "") return "https://" + gg; }
                catch (Exception) { }                                                     // Datei fehlt oder wird gerade geschrieben: die naechste versuchen
            }
            throw new SonarFehlt(Grund.Aus);
        }

        // SteelSeries vergibt bei jedem Start eine neue Adresse. Hier wird sie gesucht und gemerkt.
        static string Basis()
        {
            lock (schloss)
            {
                if (basis != null) return basis;
                Dictionary<string, object> sonar;
                try { sonar = Obj(Wert(Obj(Wert(Obj(Json(Ruf("GET", Zentrale() + "/subApps", 3000))), "subApps")), "sonar")); }
                catch (WebException) { throw new SonarFehlt(Grund.Aus); }
                if (!Ja(sonar, "isEnabled")) throw new SonarFehlt(Grund.SonarAus);
                string adr = Text(Obj(Wert(sonar, "metadata")), "webServerAddress");
                if (adr == "" || !Ja(sonar, "isRunning")) throw new SonarFehlt(Grund.Startet);
                Uri u; if (!Uri.TryCreate(adr, UriKind.Absolute, out u) || !u.IsLoopback) throw new SonarFehlt(Grund.Fehler, "not a local address");
                return basis = adr.TrimEnd('/');
            }
        }

        // Fuehrt einen Ruf aus. Ist die gemerkte Adresse tot (SteelSeries neu gestartet), wird sie einmal neu gesucht.
        static string Mit(string art, string pfad)
        {
            for (int versuch = 0; ; versuch++)
            {
                string b = Basis();
                try { return Ruf(art, b + "/" + pfad, 4000); }
                catch (WebException e)
                {
                    var a = e.Response as HttpWebResponse;
                    if (a != null) { int c = (int)a.StatusCode; a.Close(); throw new SonarFehlt(Grund.Fehler, pfad + ": HTTP " + c); }
                    lock (schloss) { if (basis == b) basis = null; }
                    if (versuch > 0) throw new SonarFehlt(Grund.Aus);
                }
            }
        }

        static Dictionary<string, string> WegeLesen(string json)
        {
            var d = new Dictionary<string, string>();
            foreach (var o in Feld(Json(json)).Select(Obj)) d[Text(o, "id")] = Text(o, "deviceId");
            return d;
        }

        public static Lautstand LautLesen()
        {
            var w = Obj(Json(Mit("GET", "volumeSettings/classic"))); var g = Obj(Wert(w, "devices")); var t = new Lautstand();
            var m = Obj(Wert(Obj(Wert(w, "masters")), "classic"));
            if (m.Count > 0) { t.Master = Zahl(m, "volume"); t.MasterStumm = Ja(m, "muted"); }
            var c = Obj(Wert(Obj(Wert(g, "chatCapture")), "classic"));
            if (c.Count > 0) { t.Mikro = Zahl(c, "volume"); t.MikroStumm = Ja(c, "muted"); }
            for (int i = 0; i < 4; i++) { var k = Obj(Wert(Obj(Wert(g, Rollen[i])), "classic")); if (k.Count > 0) t.Kanal[i] = Zahl(k, "volume"); }
            return t;
        }

        public static Stand Lesen()
        {
            if (Mit("GET", "mode/").IndexOf("classic", StringComparison.OrdinalIgnoreCase) < 0) throw new SonarFehlt(Grund.Streamer);
            var s = new Stand { Wege = WegeLesen(Mit("GET", "classicRedirections")) };
            s.Ton = LautLesen();
            foreach (var o in Feld(Json(Mit("GET", "presets/chatCapture"))).Select(Obj))
                s.Profile.Add(new Profil { Id = Text(o, "id"), Name = Text(o, "name"), Favorit = Ja(o, "isFavorite"), Platz = (int)Zahl(o, "favoritePosition") });
            foreach (var o in Feld(Json(Mit("GET", "configs/selected"))).Select(Obj))
                if (Text(o, "virtualAudioDevice") == "chatCapture") { s.ProfilId = Text(o, "id"); bilder[s.ProfilId] = Text(o, "image"); }
            BilderErgaenzen(s.Profile);
            s.Ausgaenge = WinTon.Geraete(0, Kanaele.Select(k => s.Wege.ContainsKey(k) ? s.Wege[k] : ""));
            s.Eingaenge = WinTon.Geraete(1, new[] { s.Wege.ContainsKey("mic") ? s.Wege["mic"] : "" });
            foreach (var g in s.Ausgaenge.Concat(s.Eingaenge)) if (g.Aktiv && s.Wege.Values.Contains(g.Id, StringComparer.OrdinalIgnoreCase)) g.Laut = WinTon.Laut(g.Id);
            return s;
        }


        // Welches Bildchen zu welcher Voreinstellung gehoert, steht nur in der grossen Liste (1,4 MB). Die wird deshalb nur geholt, wenn ein Favorit neu ist,
        // und gar nicht, wenn die Bildchen von SteelSeries auf diesem PC nicht zu finden sind.
        // Die Bildchen sind nur Schmuck: Klappt das Holen nicht, laeuft alles andere normal weiter, und der naechste Versuch kommt fruehestens nach einer Minute.
        static readonly System.Collections.Concurrent.ConcurrentDictionary<string, string> bilder = new System.Collections.Concurrent.ConcurrentDictionary<string, string>();
        static DateTime bilderWieder = DateTime.MinValue;
        static void BilderErgaenzen(List<Profil> l)
        {
            Profilbilder.Laden();
            if (Profilbilder.Vorhanden && l.Any(p => p.Favorit && !bilder.ContainsKey(p.Id)) && DateTime.UtcNow >= bilderWieder)
            {
                try
                {
                    foreach (var o in Feld(Json(Mit("GET", "configs"))).Select(Obj)) if (Text(o, "virtualAudioDevice") == "chatCapture") bilder[Text(o, "id")] = Text(o, "image");
                    foreach (var p in l) bilder.TryAdd(p.Id, "");
                }
                catch (Exception e) { bilderWieder = DateTime.UtcNow.AddMinutes(1); Steuerung.Protokoll(e); }
            }
            foreach (var p in l) { string b; p.Bild = bilder.TryGetValue(p.Id, out b) ? b : ""; }
        }

        // Ein Ausgang fuer alles: Game, Chat, Medien und Aux zusammen. Prueft nach und bessert einzeln nach.
        public static void Ausgang(string id)
        {
            string z = Uri.EscapeDataString(id);
            Lauter.Umziehen(id, () =>
            {
                var w = WegeLesen(Mit("PUT", "classicRedirections/render/deviceId/" + z));
                foreach (var k in Kanaele) if (!Gleich(w, k, id)) Mit("PUT", "classicRedirections/" + k + "/deviceId/" + z);
                w = WegeLesen(Mit("GET", "classicRedirections"));
                foreach (var k in Kanaele) if (!Gleich(w, k, id)) throw new SonarFehlt(Grund.Fehler, k + " stayed on the previous output");
            });
            WinTon.StandardSichern(0);
        }

        // Fuer Lauter.cs: das Geraet jedes Kanals. In "grund" kommt dazu, wie laut die gewaehlte Voreinstellung den Kanal selbst macht (in dB, beim Chat gibt es das nicht).
        // Im Streamer-Modus geht jeder Kanal auf zwei Geraete, auch in den Stream. Dort wird nichts lauter gemacht, deshalb gibt es dann keine Geraete.
        public static string[] Lage(double[] grund)
        {
            bool classic = Mit("GET", "mode/").IndexOf("classic", StringComparison.OrdinalIgnoreCase) >= 0; var w = WegeLesen(Mit("GET", "classicRedirections"));
            foreach (var o in Feld(Json(Mit("GET", "configs/selected"))).Select(Obj)) { int i = Array.IndexOf(Rollen, Text(o, "virtualAudioDevice")); if (i == 0 || i == 2 || i == 3) grund[i] = Zahl(Obj(Wert(o, "data")), "generalGain"); }
            return Kanaele.Select(k => classic && w.ContainsKey(k) ? w[k] : "").ToArray();
        }

        public static void Eingang(string id)
        {
            Mit("PUT", "classicRedirections/mic/deviceId/" + Uri.EscapeDataString(id));
            if (!Gleich(WegeLesen(Mit("GET", "classicRedirections")), "mic", id)) throw new SonarFehlt(Grund.Fehler, "mic stayed on the previous input");
            WinTon.StandardSichern(1);
        }

        static bool Gleich(Dictionary<string, string> w, string k, string id) { string v; return w.TryGetValue(k, out v) && string.Equals(v, id, StringComparison.OrdinalIgnoreCase); }

        // ---- Lautstaerke, Stumm, Voreinstellung

        static readonly string[] Rollen = { "game", "chatRender", "media", "aux", "chatCapture" }, SonarName = { "Gaming", "Chat", "Media", "Aux", "Microphone" };
        static readonly object tonSchloss = new object(); static int wartend;

        // Der Regler hier IST der Master von SteelSeries: ein einziger Befehl. Die vier Kanaele zieht SteelSeries selbst mit, genau wie in der eigenen App.
        public static void Laut(bool mikro, double wert) { Stellen(mikro, "/Volume/" + Math.Max(0, Math.Min(1, wert)).ToString("0.####", Inv)); }
        public static void Stumm(bool mikro, bool an) { Stellen(mikro, "/Mute/" + (an ? "true" : "false")); }
        static void Stellen(bool mikro, string was)
        {
            Interlocked.Increment(ref wartend);
            lock (tonSchloss) { Interlocked.Decrement(ref wartend); Mit("PUT", "volumeSettings/classic/" + (mikro ? "chatCapture" : "Master") + was); }
            Melden(mikro ? 16 : 15);
        }
        public static void ProfilWaehlen(string id) { Mit("PUT", "configs/" + Uri.EscapeDataString(id) + "/select"); neuLesen.Change(30, Timeout.Infinite); }

        // ---- Gleichlauf mit dem SteelSeries-Fenster
        //
        // Stellt ein anderes Programm etwas um, erfaehrt ein offenes SteelSeries-Fenster davon nichts. Deshalb wird ihm jeder Regler angesagt: Sonars eigenes Windows-Geraet
        // kurz um 0,2 % bewegen (unhoerbar), darauf schickt Sonar dem Fenster den Stand von Master und diesem Kanal.
        //
        // Dabei gilt: immer nur eins nach dem anderen, und warten, bis Sonar die Ansage bestaetigt hat (meist 20 ms). Ueberschneiden sich zwei Sachen, haengt Sonar sofort 150 ms,
        // und eine Ansage, die erst nach dem naechsten Befehl ankommt, wuerde den Master wieder hochziehen. Neue Werte vom Regler haben Vorrang vor den Ansagen.

        static readonly object meldSchloss = new object(); static int offen, gestellt, reihum; static bool meldet;

        static void Melden(int welche)
        {
            gestellt = Environment.TickCount;
            lock (meldSchloss) { offen |= welche; if (meldet) return; meldet = true; }
            Task.Run((Action)Ansagen);
        }

        static void Ansagen()
        {
            try
            {
                for (;;)
                {
                    var h = FindWindow("Chrome_WidgetWin_1", "SteelSeries GG");
                    if (h != IntPtr.Zero && IsIconic(h)) while (Environment.TickCount - gestellt < 200) Thread.Sleep(40);      // verkleinert: einmal am Ende reicht
                    lock (meldSchloss)
                    {
                        if (h == IntPtr.Zero) offen = 0;                                  // SteelSeries ist zu, es schaut keiner zu
                        if (offen == 0) { meldet = false; return; }
                        do reihum = (reihum + 1) % 5; while ((offen & 1 << reihum) == 0);
                        offen &= ~(1 << reihum);
                    }
                    while (Volatile.Read(ref wartend) > 0) Thread.Sleep(1);
                    lock (tonSchloss) Ansage(reihum);
                }
            }
            catch (Exception e) { lock (meldSchloss) meldet = false; Steuerung.Protokoll(e); }                              // betrifft nur die Anzeige im SteelSeries-Fenster
        }

        static void Ansage(int i)
        {
            var t = LautLesen(); double v = i == 4 ? t.Mikro : t.Kanal[i];
            if (i == 4 && v > t.Master + .001) { signal.Change(200, Timeout.Infinite); return; }                             // die Ansage wuerde den Master auf die Mikro-Lautstaerke anheben
            if (ohr == null) OhrAuf();
            ohrZu.Change(20000, Timeout.Infinite);
            WinTon.Stupsen(SonarName[i], w => { erwartet = w; erwarteteRolle = Rollen[i]; bestaetigt.Reset(); });
            if (ohr == null) Thread.Sleep(80); else bestaetigt.WaitOne(300);
            if (t.Master < .002 && i < 4) Mit("PUT", "volumeSettings/classic/Master/Volume/0");                             // ganz unten geht der Stups nach oben und zieht den Master mit
        }

        // Hoert mit, was Sonar seinem Fenster schickt. Nur daran laesst sich erkennen, dass eine Ansage durch ist.
        static volatile ClientWebSocket ohr; static volatile string erwarteteRolle = ""; static double erwartet; static readonly ManualResetEvent bestaetigt = new ManualResetEvent(false);
        static readonly Timer ohrZu = new Timer(o => { var s = ohr; ohr = null; if (s != null) s.Abort(); });

        static void OhrAuf()
        {
            var s = new ClientWebSocket(); s.Options.Proxy = null;
            try { if (s.ConnectAsync(new Uri(Basis().Replace("http://", "ws://") + "/sock"), CancellationToken.None).Wait(800)) { ohr = s; Task.Run(() => Horchen(s)); return; } }
            catch (AggregateException) { }
            s.Abort();
        }

        static void Horchen(ClientWebSocket s)
        {
            var b = new byte[65536];
            try
            {
                while (s.State == WebSocketState.Open)
                {
                    int n = 0; WebSocketReceiveResult r;
                    do { r = s.ReceiveAsync(new ArraySegment<byte>(b, n, b.Length - n), CancellationToken.None).Result; n += r.Count; } while (!r.EndOfMessage && n < b.Length);
                    string text = Encoding.UTF8.GetString(b, 0, n); if (!r.EndOfMessage || text.IndexOf("SONAR_EVENT_VOLUME_DATA", StringComparison.Ordinal) < 0) continue;
                    var k = Obj(Wert(Obj(Wert(Obj(Wert(Obj(Wert(Obj(Json(text)), "data")), "devices")), erwarteteRolle)), "classic"));
                    if (k.Count > 0 && Math.Abs(Zahl(k, "volume") - Volatile.Read(ref erwartet)) < .0005) bestaetigt.Set();
                }
            }
            catch (Exception) { }                                                         // Verbindung weg, zum Beispiel weil SteelSeries neu startet. Beim naechsten Mal wird neu verbunden.
            if (ohr == s) ohr = null;
            s.Dispose();
        }

        // Zwei Umwege fuer seltene Faelle. Das Fenster liest darauf alles neu, laesst dabei aber jedes Mal ein paar Reste liegen, also nie beim Ziehen und immer nur einmal am Ende.
        //  - signal: Windows setzt das Standard-Mikrofon noch einmal auf sich selbst. Es aendert sich nichts, aber Sonar bekommt Bescheid.
        //  - neuLesen: dieselbe Meldung, die Sonar beim Start an SteelSeries schickt. Nur so erfaehrt das Fenster von einer neuen Voreinstellung.
        static readonly Timer signal = new Timer(o => { try { WinTon.Signal(); } catch (Exception e) { Steuerung.Protokoll(e); } });
        static readonly Timer neuLesen = new Timer(o =>
        {
            try { if (FindWindow("Chrome_WidgetWin_1", "SteelSeries GG") != IntPtr.Zero) Ruf("POST", Zentrale() + "/subApps/ready", 3000, "{\"name\":\"sonar\"}"); }
            catch (Exception e) { Steuerung.Protokoll(e); }
        });

        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindow(string klasse, string titel);
        [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
    }

    // ---------------------------------------------------------------- Windows (Core Audio)

    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class GeraeteListe { }

    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IListe
    {
        [PreserveSig] int EnumAudioEndpoints(int richtung, int maske, out ISammlung c);
        [PreserveSig] int GetDefaultAudioEndpoint(int richtung, int rolle, out IGeraet d);
        [PreserveSig] int GetDevice([MarshalAs(UnmanagedType.LPWStr)] string id, out IGeraet d);
    }
    [ComImport, Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface ISammlung { [PreserveSig] int GetCount(out int n); [PreserveSig] int Item(int i, out IGeraet d); }

    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IGeraet
    {
        [PreserveSig] int Activate(ref Guid iid, int ctx, IntPtr p, [MarshalAs(UnmanagedType.IUnknown)] out object o);
        [PreserveSig] int OpenPropertyStore(int zugriff, out IEigenschaften s);
        [PreserveSig] int GetId([MarshalAs(UnmanagedType.LPWStr)] out string id);
        [PreserveSig] int GetState(out int s);
    }
    [StructLayout(LayoutKind.Sequential)] struct Schluessel { public Guid G; public int P; public Schluessel(string g, int p) { G = new Guid(g); P = p; } }
    [StructLayout(LayoutKind.Explicit, Size = 24)] struct Inhalt { [FieldOffset(0)] public short Art; [FieldOffset(8)] public IntPtr Z; [FieldOffset(8)] public uint U; }

    [ComImport, Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IEigenschaften
    {
        [PreserveSig] int GetCount(out int n);
        [PreserveSig] int GetAt(int i, out Schluessel k);
        [PreserveSig] int GetValue(ref Schluessel k, out Inhalt v);
    }
    [ComImport, Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IPegel { [PreserveSig] int GetPeakValue(out float f); }

    [ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface ILautstaerke
    {
        void A(); void B(); void C(); void D();
        [PreserveSig] int SetMasterVolumeLevelScalar(float v, ref Guid wer);
        void E();
        [PreserveSig] int GetMasterVolumeLevelScalar(out float v);
    }

    // Damit stellt auch die Windows-Tonsteuerung das Standardgeraet um.
    [ComImport, Guid("870AF99C-171D-4F9E-AF0D-E63DF40C2BC9")] class Richtlinie { }
    [ComImport, Guid("F8679F50-850A-41CF-9C72-430F290290C8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IRichtlinie
    {
        void A(); void B(); void C(); void D(); void E(); void F(); void G(); void H(); void I(); void J();
        [PreserveSig] int SetDefaultEndpoint([MarshalAs(UnmanagedType.LPWStr)] string id, int rolle);
    }

    public static class WinTon
    {
        [DllImport("ole32.dll")] static extern int PropVariantClear(ref Inhalt v);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, EntryPoint = "LoadLibraryExW")] static extern IntPtr LoadLibraryEx(string datei, IntPtr nichts, int wie);       // 0x802: nur zum Lesen, und nur aus dem Windows-Ordner
        [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "LoadStringW")] static extern int LoadString(IntPtr d, int nr, StringBuilder text, int platz);

        static readonly Schluessel KName = new Schluessel("a45c254e-df1c-4efd-8020-67d146a850e0", 2);
        static readonly Schluessel KKlammer = new Schluessel("b3f8fa53-0004-438e-9003-51a46e139bfc", 6);
        static readonly Schluessel KForm = new Schluessel("1da5d803-d492-4edd-8c23-e0c0ffee7f0e", 0);


        static string Text(IEigenschaften s, Schluessel k)
        {
            Inhalt v; if (s.GetValue(ref k, out v) != 0) return "";
            string r = v.Art == 31 ? Marshal.PtrToStringUni(v.Z) : v.Art == 19 ? v.U.ToString(CultureInfo.InvariantCulture) : "";
            PropVariantClear(ref v); return r ?? "";
        }

        // Die Namen, die Windows und die Treiber von sich aus vergeben, etwa "Lautsprecher", in der Sprache dieses PCs: ein Teil steht in der Registry, die anderen in dem Windows-Dienst, der die Geraete anlegt.
        static readonly Lazy<HashSet<string>> vonWindows = new Lazy<HashSet<string>>(() =>
        {
            var h = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            using (var k = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\MediaCategories")) if (k != null) foreach (var n in k.GetSubKeyNames()) using (var e = k.OpenSubKey(n)) h.Add(e == null ? "" : e.GetValue("Name") as string ?? "");
            var d = LoadLibraryEx("AudioEndpointBuilder.dll", IntPtr.Zero, 0x802); var t = new StringBuilder(260); for (int i = 102; i <= 114; i++) if (LoadString(d, i, t, t.Capacity) > 0) h.Add(t.ToString());
            return h;
        });

        static Geraet Lesen(IGeraet d)
        {
            var g = new Geraet(); int z; d.GetId(out g.Id); d.GetState(out z); g.Aktiv = z == 1;
            IEigenschaften s; if (d.OpenPropertyStore(0, out s) != 0) return g;
            g.Name = Text(s, KName); g.Detail = Text(s, KKlammer); g.Eigen = !vonWindows.Value.Contains(g.Name); int.TryParse(Text(s, KForm), out g.Form);
            Marshal.ReleaseComObject(s);
            return g;
        }

        static bool IstSonar(Geraet g) { return g.Detail.StartsWith("SteelSeries Sonar", StringComparison.OrdinalIgnoreCase) || g.Name.StartsWith("SteelSeries Sonar", StringComparison.OrdinalIgnoreCase); }

        static List<Geraet> Alle(IListe l, int richtung)
        {
            var r = new List<Geraet>(); ISammlung c; int n;
            if (l.EnumAudioEndpoints(richtung, 1, out c) != 0 || c.GetCount(out n) != 0) return r;
            for (int i = 0; i < n; i++) { IGeraet d; if (c.Item(i, out d) == 0) { r.Add(Lesen(d)); Marshal.ReleaseComObject(d); } }
            Marshal.ReleaseComObject(c);
            return r;
        }

        // Die Geraeteliste bei Windows abzuholen ist das Teuerste am ganzen Lesen: rund 3 ms je Richtung, auch wenn sich nichts geaendert hat.
        // Fuer die Anzeige wird sie deshalb gemerkt und nur bei jedem zweiten Lesen neu geholt, also alle 2 Sekunden. Beim Oeffnen des Fensters
        // gilt das Gemerkte sofort als veraltet (Frisch). Nur die Anzeige nutzt das. Beim Umstellen fragt das Programm Windows weiter jedes Mal frisch.
        static readonly List<Geraet>[] gemerkt = new List<Geraet>[2]; static readonly int[] gemerktUm = new int[2];
        public static void Frisch() { lock (gemerkt) gemerkt[0] = gemerkt[1] = null; }
        static Geraet Kopie(Geraet g) { return new Geraet { Id = g.Id, Name = g.Name, Detail = g.Detail, Form = g.Form, Aktiv = g.Aktiv, Eigen = g.Eigen, Laut = g.Laut }; }

        static List<Geraet> Gemerkt(IListe l, int richtung)
        {
            lock (gemerkt) if (gemerkt[richtung] != null && unchecked(Environment.TickCount - gemerktUm[richtung]) < 1500) return gemerkt[richtung].Select(Kopie).ToList();
            var r = Alle(l, richtung);
            if (r.Count > 0) lock (gemerkt) { gemerkt[richtung] = r.Select(Kopie).ToList(); gemerktUm[richtung] = Environment.TickCount; }
            return r;
        }

        // Alle echten Geraete, die gerade da sind, dazu die gewaehlten, auch wenn sie gerade fehlen.
        public static List<Geraet> Geraete(int richtung, IEnumerable<string> gewaehlt)
        {
            var l = (IListe)new GeraeteListe();
            try
            {
                var r = Gemerkt(l, richtung).Where(g => !IstSonar(g)).ToList();
                foreach (var id in gewaehlt.Where(x => x != "").Distinct(StringComparer.OrdinalIgnoreCase))
                {
                    if (r.Any(g => string.Equals(g.Id, id, StringComparison.OrdinalIgnoreCase))) continue;
                    IGeraet d; if (l.GetDevice(id, out d) != 0) continue;
                    var g2 = Lesen(d); Marshal.ReleaseComObject(d); if (!IstSonar(g2)) { g2.Aktiv = false; r.Add(g2); }
                }
                return r.OrderBy(g => Rang(g)).ThenBy(g => g.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
            }
            finally { Marshal.ReleaseComObject(l); }
        }

        // Reihenfolge im Fenster, solange der Nutzer nichts verschoben hat: nach Namen, Bluetooth zuletzt.
        static int Rang(Geraet g) { return g.Detail.IndexOf("Bluetooth", StringComparison.OrdinalIgnoreCase) >= 0 ? 1 : 0; }

        // Windows schaltet nach Treiber-Updates oder neuen Bluetooth-Geraeten gern selbst um, dann laeuft der Ton an SteelSeries vorbei.
        // Beim Umstellen wird das still wieder gerade gezogen. Steht dort schon ein Sonar-Geraet, passiert nichts.
        public static bool StandardSichern(int richtung)
        {
            bool geaendert = false; var l = (IListe)new GeraeteListe();
            try
            {
                List<Geraet> sonar = null;
                for (int rolle = 0; rolle < 3; rolle++)
                {
                    IGeraet d; bool passt = false;
                    if (l.GetDefaultAudioEndpoint(richtung, rolle, out d) == 0) { passt = IstSonar(Lesen(d)); Marshal.ReleaseComObject(d); }
                    if (passt) continue;
                    if (sonar == null) sonar = Alle(l, richtung).Where(IstSonar).ToList();
                    string ende = richtung == 1 ? "Microphone" : rolle == 2 ? "Chat" : "Gaming";
                    var ziel = sonar.FirstOrDefault(g => g.Name.EndsWith(ende, StringComparison.OrdinalIgnoreCase));
                    if (ziel == null) continue;
                    var p = (IRichtlinie)new Richtlinie();
                    if (p.SetDefaultEndpoint(ziel.Id, rolle) == 0) geaendert = true;
                    Marshal.ReleaseComObject(p);
                }
            }
            finally { Marshal.ReleaseComObject(l); }
            return geaendert;
        }

        // Die Lautstaerke, die Windows selbst fuer ein Geraet gespeichert hat (die Prozentzahl neben dem Namen).
        static ILautstaerke Steller(string id)
        {
            var l = (IListe)new GeraeteListe(); IGeraet d; object o = null;
            if (l.GetDevice(id, out d) == 0) { Guid g = typeof(ILautstaerke).GUID; if (d.Activate(ref g, 23, IntPtr.Zero, out o) != 0) o = null; Marshal.ReleaseComObject(d); }
            Marshal.ReleaseComObject(l); return o as ILautstaerke;
        }
        public static double Laut(string id)
        {
            var s = Steller(id); if (s == null) return -1;
            try { float v; return s.GetMasterVolumeLevelScalar(out v) == 0 ? v : -1; } finally { Marshal.ReleaseComObject(s); }
        }
        public static void LautSetzen(string id, double v)
        {
            var s = Steller(id); if (s == null) throw new SonarFehlt(Grund.Fehler, "device has no volume control");
            try { Guid wer = Guid.Empty; int f = s.SetMasterVolumeLevelScalar((float)Math.Max(0, Math.Min(1, v)), ref wer); if (f != 0) throw new SonarFehlt(Grund.Fehler, "set volume: 0x" + f.ToString("X8")); }
            finally { Marshal.ReleaseComObject(s); }
        }

        // Bewegt eins von Sonars eigenen Geraeten um 0,2 % und gleich wieder zurueck, zusammen etwa 1,5 ms. Angesprochen wird es ueber das Ende seines Namens.
        static readonly Dictionary<string, string> sonarIds = new Dictionary<string, string>();
        public static void Stupsen(string ende, Action<double> vorher)
        {
            string id;
            if (!sonarIds.TryGetValue(ende, out id)) { id = SonarGeraet(0, ende); if (id == "") return; sonarIds[ende] = id; }
            var s = Steller(id); if (s == null) { sonarIds.Remove(ende); return; }
            try { float v; Guid wer = Guid.Empty; if (s.GetMasterVolumeLevelScalar(out v) != 0) return; vorher(v); s.SetMasterVolumeLevelScalar(v < .002f ? v + .002f : v - .002f, ref wer); s.SetMasterVolumeLevelScalar(v, ref wer); }
            finally { Marshal.ReleaseComObject(s); }
        }

        // Setzt das Standard-Mikrofon noch einmal auf sich selbst. Es bleibt also alles, wie es ist, nur sagt Windows dabei jedem Bescheid, der zuhoert (etwa 6 ms).
        public static void Signal()
        {
            var l = (IListe)new GeraeteListe(); IGeraet d = null; string id = null;
            try { if (l.GetDefaultAudioEndpoint(1, 1, out d) == 0 || l.GetDefaultAudioEndpoint(0, 1, out d) == 0) { d.GetId(out id); Marshal.ReleaseComObject(d); } }
            finally { Marshal.ReleaseComObject(l); }
            if (id == null) return;
            var p = (IRichtlinie)new Richtlinie(); try { p.SetDefaultEndpoint(id, 1); } finally { Marshal.ReleaseComObject(p); }
        }

        // Fuer Live-Pegel im Regler. Liest nur den Wert, den Windows ohnehin misst, nimmt nichts auf.
        public sealed class Messer
        {
            string id = ""; IPegel p;
            public void Auf(string neu)
            {
                if (neu == id) return;
                Zu(); id = neu ?? ""; if (id == "") return;
                var l = (IListe)new GeraeteListe(); IGeraet d;
                if (l.GetDevice(id, out d) == 0) { object o; Guid g = typeof(IPegel).GUID; if (d.Activate(ref g, 23, IntPtr.Zero, out o) == 0) p = (IPegel)o; Marshal.ReleaseComObject(d); }
                Marshal.ReleaseComObject(l);
            }
            public void Zu() { if (p != null) Marshal.ReleaseComObject(p); p = null; id = ""; }
            public float Wert() { float f; if (p == null) return 0; if (p.GetPeakValue(out f) != 0) { Zu(); return 0; } return f; }
        }

        // Sonars eigene Windows-Geraete. Aufnahme "Microphone" ist das bearbeitete Mikrofon, also das, was andere hoeren.
        public static string SonarGeraet(int richtung, string ende)
        {
            var l = (IListe)new GeraeteListe();
            try { var g = Alle(l, richtung).FirstOrDefault(x => IstSonar(x) && x.Name.EndsWith(ende, StringComparison.OrdinalIgnoreCase)); return g == null ? "" : g.Id; }
            finally { Marshal.ReleaseComObject(l); }
        }
    }
}
