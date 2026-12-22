// Mixer for SteelSeries Sonar: Messlauf fuer Entwickler. "SonarMixer.exe --measure 20 result.txt" baut das Fenster weit neben dem Bildschirm auf,
// laesst es 20 Sekunden so laufen, als waere es offen, und schreibt auf, was das an Rechenzeit und Speicher kostet.
// Liest nur, stellt nichts um, zeigt kein Symbol neben der Uhr und stoert einen laufenden Mixer nicht. SteelSeries GG muss dafuer laufen.
//
// Zusaetze hinter dem Dateinamen: startonly (nur den Start messen), state (aufschreiben, was gelesen wurde, mit den Namen der Geraete),
// nometer, noread, novolume (je einen Takt abstellen, um zu sehen, was er kostet).
using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace SonarMixer
{
    sealed partial class Steuerung
    {
        [StructLayout(LayoutKind.Sequential)] struct SPEICHERZAHLEN { public int cb, Seitenfehler; public IntPtr SpitzeSatz, Satz, a, b, c, d, Zugesagt, SpitzeZugesagt; }
        [DllImport("psapi.dll")] static extern bool GetProcessMemoryInfo(IntPtr p, ref SPEICHERZAHLEN z, int groesse);
        [DllImport("kernel32.dll")] static extern bool QueryProcessCycleTime(IntPtr p, out ulong takte);
        // Rechenzeit auf den Takt genau (Windows selbst zaehlt sonst nur in Schritten von 16 ms)
        internal static double BauZeit; internal static double Mhz { get { return mhz; } }
        static readonly double mhz = Convert.ToDouble(Microsoft.Win32.Registry.GetValue(@"HKEY_LOCAL_MACHINE\HARDWARE\DESCRIPTION\System\CentralProcessor\0", "~MHz", 3400), CultureInfo.InvariantCulture);

        static SPEICHERZAHLEN Zahlen() { var m = new SPEICHERZAHLEN { cb = Marshal.SizeOf(typeof(SPEICHERZAHLEN)) }; GetProcessMemoryInfo(GetCurrentProcess(), ref m, m.cb); return m; }
        static string Mb(IntPtr b) { return ((long)b / 1048576.0).ToString("0.0", CultureInfo.InvariantCulture); }
        static string F(string muster, params object[] w) { return string.Format(CultureInfo.InvariantCulture, muster, w); }
        [DllImport("ole32.dll", EntryPoint = "PropVariantClear")] static extern int InhaltLeeren(ref Inhalt v);

        // Der gelesene Stand als Text. Damit laesst sich pruefen, ob zwei Fassungen genau dasselbe lesen.
        static string StandText(Stand s)
        {
            var t = new StringBuilder(); Func<double, string> zahl = x => x.ToString("R", CultureInfo.InvariantCulture);
            foreach (var k in s.Wege.Keys.OrderBy(x => x, StringComparer.Ordinal)) t.AppendLine("  route " + k + " = " + s.Wege[k]);
            t.AppendLine(F("  volume master={0} muted={1} mic={2} muted={3} channels={4}", zahl(s.Ton.Master), s.Ton.MasterStumm, zahl(s.Ton.Mikro), s.Ton.MikroStumm, string.Join(" ", s.Ton.Kanal.Select(zahl))));
            t.AppendLine("  selected preset = " + s.ProfilId);
            foreach (var p in s.Profile) t.AppendLine(F("  preset {0} | {1} | image={4} | favorite={2} position={3}", p.Id, p.Name, p.Favorit, p.Platz, p.Bild));
            foreach (var g in s.Ausgaenge) t.AppendLine(F("  output {0} | {1} | {2} | form={3} active={4} volume={5}", g.Id, g.Name, g.Detail, g.Form, g.Aktiv, zahl(g.Laut)));
            foreach (var g in s.Eingaenge) t.AppendLine(F("  input {0} | {1} | {2} | form={3} active={4} volume={5}", g.Id, g.Name, g.Detail, g.Form, g.Aktiv, zahl(g.Laut)));
            return t.ToString();
        }

        // Wo die Zeit beim Lesen der Windows-Geraete bleibt (Uhrzeit je Schritt, ein Durchgang = Ausgaenge + Eingaenge).
        static string Zerlegt()
        {
            const int n = 20; long neu = 0, liste = 0, stueck = 0, eigen = 0, laut = 0; int geraete = 0; var name = new Schluessel("a45c254e-df1c-4efd-8020-67d146a850e0", 2);
            for (int k = 0; k < n; k++)
                for (int richtung = 0; richtung < 2; richtung++)
                {
                    long a = Stopwatch.GetTimestamp(); var l = (IListe)new GeraeteListe(); long b = Stopwatch.GetTimestamp(); neu += b - a;
                    ISammlung c; int anz; l.EnumAudioEndpoints(richtung, 1, out c); c.GetCount(out anz); a = Stopwatch.GetTimestamp(); liste += a - b;
                    for (int i = 0; i < anz; i++)
                    {
                        IGeraet d; string id; int zustand; c.Item(i, out d); d.GetId(out id); d.GetState(out zustand); b = Stopwatch.GetTimestamp(); stueck += b - a;
                        IEigenschaften e; if (d.OpenPropertyStore(0, out e) == 0) { Inhalt v; if (e.GetValue(ref name, out v) == 0) InhaltLeeren(ref v); Marshal.ReleaseComObject(e); }
                        a = Stopwatch.GetTimestamp(); eigen += a - b;
                        if (i == 0)
                        {
                            object o; Guid g = typeof(ILautstaerke).GUID; if (d.Activate(ref g, 23, IntPtr.Zero, out o) == 0) { float f; ((ILautstaerke)o).GetMasterVolumeLevelScalar(out f); Marshal.ReleaseComObject(o); }
                            b = Stopwatch.GetTimestamp(); laut += b - a; a = b;
                        }
                        Marshal.ReleaseComObject(d); geraete++;
                    }
                    Marshal.ReleaseComObject(c); Marshal.ReleaseComObject(l);
                }
            double ms = 1000.0 / Stopwatch.Frequency / n;
            return F("create_enumerator={0:0.00}  enumerate={1:0.00}  id_and_state={2:0.00}  read_names={3:0.00}  volume_2x={4:0.00}  (ms per pass, {5} devices)", neu * ms, liste * ms, stueck * ms, eigen * ms, laut * ms, geraete / n);
        }

        public async void Probe(double sekunden, string datei)
        {
            var z = new StringBuilder(); var ich = Process.GetCurrentProcess();
            Func<double> cpu = () => { ulong t; QueryProcessCycleTime(GetCurrentProcess(), out t); return t / (mhz * 1000.0); };
            Func<Task> ruhe = async () => await w.Dispatcher.InvokeAsync(() => { }, DispatcherPriority.ContextIdle);
            try
            {
                z.AppendLine(F("start_to_window_built_ms={0:0}  cpu_ms={1:0.0}  (of which before Main {2:0.0}, building the window from XAML {3:0.0})", (DateTime.Now - ich.StartTime).TotalMilliseconds, cpu(), Programm.RechenzeitAmAnfang, BauZeit));

                // unsichtbar aufbauen, genau wie beim echten Start
                var h = new WindowInteropHelper(w); h.EnsureHandle();
                SetWindowLongPtr(h.Handle, -20, (IntPtr)((long)GetWindowLongPtr(h.Handle, -20) | 0x80));
                wurzel.Opacity = 0; w.ShowActivated = false; w.Left = -20000; w.Top = -20000; w.Show(); w.Hide();

                var uhr = Stopwatch.StartNew(); double c0 = cpu();
                var erster = await Task.Run(() => Sonar.Lesen()); Anwenden(erster); await ruhe();
                z.AppendLine(F("first_read_ms={0:0}  cpu_ms={1:0.0}", uhr.Elapsed.TotalMilliseconds, cpu() - c0));
                z.AppendLine(F("start_total_ms={0:0}  cpu_ms={1:0.0}", (DateTime.Now - ich.StartTime).TotalMilliseconds, cpu()));
                if (Array.IndexOf(Environment.GetCommandLineArgs(), "state") >= 0)
                {
                    z.AppendLine("state (first read):"); z.Append(StandText(erster));
                    await Task.Delay(1100); z.AppendLine("state (second read, device list from cache):"); z.Append(StandText(await Task.Run(() => Sonar.Lesen())));
                    await Task.Delay(1100); z.AppendLine("state (third read, device list fetched again):"); z.Append(StandText(await Task.Run(() => Sonar.Lesen())));
                }
                if (Array.IndexOf(Environment.GetCommandLineArgs(), "startonly") >= 0) { File.WriteAllText(datei, z.ToString()); beendet = true; Application.Current.Shutdown(); return; }
                GC.Collect(); var m = Zahlen();
                z.AppendLine(F("after_start: committed_mb={0}  working_set_mb={1}  managed_mb={2:0.0}", Mb(m.Zugesagt), Mb(m.Satz), GC.GetTotalMemory(false) / 1048576.0));

                uhr.Restart(); c0 = cpu(); for (int i = 0; i < 20; i++) await Task.Run(() => Sonar.Lesen());
                z.AppendLine(F("full_read: wall_ms={0:0.0}  cpu_ms={1:0.00}  (per pass, mean of 20)", uhr.Elapsed.TotalMilliseconds / 20, (cpu() - c0) / 20));
                uhr.Restart(); c0 = cpu(); for (int i = 0; i < 20; i++) await Task.Run(() => { WinTon.Frisch(); Sonar.Lesen(); });
                z.AppendLine(F("full_read_fresh: wall_ms={0:0.0}  cpu_ms={1:0.00}  (without the cached device list, mean of 20)", uhr.Elapsed.TotalMilliseconds / 20, (cpu() - c0) / 20));
                uhr.Restart(); c0 = cpu(); for (int i = 0; i < 40; i++) await Task.Run(() => Sonar.LautLesen());
                z.AppendLine(F("volume_read: wall_ms={0:0.0}  cpu_ms={1:0.00}  (per pass, mean of 40)", uhr.Elapsed.TotalMilliseconds / 40, (cpu() - c0) / 40));

                uhr.Restart(); c0 = cpu(); for (int i = 0; i < 20; i++) await Task.Run(() => { WinTon.Geraete(0, new string[0]); WinTon.Geraete(1, new string[0]); });
                z.AppendLine(F("device_read: wall_ms={0:0.0}  cpu_ms={1:0.00}  (outputs + inputs, mean of 20)", uhr.Elapsed.TotalMilliseconds / 20, (cpu() - c0) / 20));

                z.AppendLine("device_read_parts: " + await Task.Run(() => Zerlegt()));

                await Task.Delay(1000); c0 = cpu(); await Task.Delay(5000);
                z.AppendLine(F("hidden_5s: cpu_ms={0:0.00}", cpu() - c0));

                // Fenster "offen": alles laeuft wie nach einem Klick auf das Symbol, nur ohne nach vorn zu kommen
                double pegelSumme = 0; int pegelZahl = 0;
                var wach = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
                wach.Tick += (o, e) => { ohneFokus = 0; pegelSumme += aus.Pegel + ein.Pegel; pegelZahl++; };
                Func<Task<string>> auf = async () =>
                {
                    int f0 = Zahlen().Seitenfehler; double c = cpu(); var u = Stopwatch.StartNew();
                    offen = true; ohneFokus = 0; symbolNr++; w.Left = -20000; w.Top = -20000; w.Show();
                    var weich = new CubicEase { EasingMode = EasingMode.EaseOut }; var dauer = TimeSpan.FromMilliseconds(170);
                    wurzel.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0, 1, dauer) { EasingFunction = weich });
                    schub.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(14, 0, dauer) { EasingFunction = weich });
                    WinTon.Frisch(); takt.Start(); lautTakt.Start(); pegelTakt.Start(); wach.Start(); Auffrischen();
                    await ruhe(); double bild = u.Elapsed.TotalMilliseconds;
                    await Task.Delay(400);
                    return F("to_first_frame_ms={0:0.0}  cpu_first_0.4s_ms={1:0.0}  page_faults={2}", bild, cpu() - c, Zahlen().Seitenfehler - f0);
                };
                Func<Task> zu = async () => { wach.Stop(); Verstecken(); await Task.Delay(700); };

                z.AppendLine("open_1 (first time): " + await auf());
                var schalter = Environment.GetCommandLineArgs();            // zum Zerlegen: einzelne Takte abstellen
                if (Array.IndexOf(schalter, "nometer") >= 0) { pegelTakt.Stop(); z.AppendLine("(without the level meter)"); }
                if (Array.IndexOf(schalter, "noread") >= 0) { takt.Stop(); z.AppendLine("(without the full read)"); }
                if (Array.IndexOf(schalter, "novolume") >= 0) { lautTakt.Stop(); z.AppendLine("(without the volume read)"); }
                await Task.Delay(1500); pegelSumme = 0; pegelZahl = 0;
                c0 = cpu(); int g0 = GC.CollectionCount(0); uhr.Restart(); await Task.Delay((int)(sekunden * 1000)); double dauerS = uhr.Elapsed.TotalSeconds, cOffen = cpu() - c0;
                z.AppendLine(F("open_{0:0}s: cpu_ms_per_second={1:0.0}  = {2:0.00} % of one core  gc_runs={3}  mean_level={4:0.00}", dauerS, cOffen / dauerS, cOffen / dauerS / 10, GC.CollectionCount(0) - g0, pegelZahl == 0 ? 0 : pegelSumme / pegelZahl / 2));
                m = Zahlen(); z.AppendLine(F("open: committed_mb={0}  working_set_mb={1}", Mb(m.Zugesagt), Mb(m.Satz)));
                await zu();

                z.AppendLine("open_2 (again right away, memory still loaded): " + await auf()); await zu();

                GC.Collect(); SetProcessWorkingSetSize(GetCurrentProcess(), (IntPtr)(-1), (IntPtr)(-1)); await Task.Delay(1500);
                m = Zahlen(); z.AppendLine(F("after_trim: committed_mb={0}  working_set_mb={1}", Mb(m.Zugesagt), Mb(m.Satz)));
                z.AppendLine("open_3 (after trimming memory): " + await auf()); await zu();

                await Task.Delay(4500); c0 = cpu(); await Task.Delay(3000); m = Zahlen();
                z.AppendLine(F("end: committed_mb={0}  working_set_mb={1}  hidden_3s_cpu_ms={2:0.00}  cpu_total_ms={3:0}", Mb(m.Zugesagt), Mb(m.Satz), cpu() - c0, cpu()));
            }
            catch (Exception e) { z.AppendLine("ERROR: " + e); }
            try { File.WriteAllText(datei, z.ToString()); } catch (Exception) { }
            beendet = true; Application.Current.Shutdown();
        }
    }

    static partial class Programm
    {
        internal static double RechenzeitAmAnfang;
        [DllImport("kernel32.dll")] static extern bool QueryProcessCycleTime(IntPtr p, out ulong takte);
        [DllImport("kernel32.dll")] static extern IntPtr GetCurrentProcess();
        [MethodImpl(MethodImplOptions.NoInlining)]
        static int ProbeLauf(string sekunden, string datei)
        {
            ulong t; QueryProcessCycleTime(GetCurrentProcess(), out t); RechenzeitAmAnfang = t / (Steuerung.Mhz * 1000.0);
            RenderOptions.ProcessRenderMode = RenderMode.SoftwareOnly;
            var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            app.DispatcherUnhandledException += (s, e) => { try { File.AppendAllText(datei, "ERROR in window: " + e.Exception + "\r\n"); } catch (Exception) { } e.Handled = true; };
            app.Startup += (s, e) =>
            {
                ulong a, b; QueryProcessCycleTime(GetCurrentProcess(), out a); var st = new Steuerung(); QueryProcessCycleTime(GetCurrentProcess(), out b);
                Steuerung.BauZeit = (b - a) / (Steuerung.Mhz * 1000.0); st.Probe(double.Parse(sekunden, CultureInfo.InvariantCulture), datei);
            };
            app.Run(); return 0;
        }
    }
}
