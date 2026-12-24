// Mixer for SteelSeries Sonar: ein Klick auf das Symbol unten rechts, ein kleines Fenster, ein Ausgang, ein Eingang.
// SteelSeries Sonar macht im Hintergrund die Arbeit, dieses Programm bedient es nur.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;

[assembly: AssemblyTitle("Mixer for SteelSeries Sonar")]
[assembly: AssemblyProduct("Mixer for SteelSeries Sonar")]
[assembly: AssemblyDescription("Unofficial tray mixer for SteelSeries Sonar")]
[assembly: AssemblyVersion("1.5.0.0")]
[assembly: AssemblyFileVersion("1.5.0.0")]
[assembly: TargetFramework(".NETFramework,Version=v4.8", FrameworkDisplayName = ".NET Framework 4.8")]

namespace SonarMixer
{
    // ---------------------------------------------------------------- Bausteine des Fensters

    static class Dp
    {
        public static DependencyProperty Neu<T, B>(string name, T start) { return DependencyProperty.Register(name, typeof(T), typeof(B), new FrameworkPropertyMetadata(start, FrameworkPropertyMetadataOptions.AffectsRender)); }
    }

    static class Farbe
    {
        public static Brush Von(string f) { var b = (SolidColorBrush)new BrushConverter().ConvertFromString(f); b.Freeze(); return b; }
    }

    // Der Regler: dunkle Bahn, darin der Live-Pegel, heller Griff mit violettem Strich.
    public sealed class Regler : Slider
    {
        public event Action<double> Gezogen;                 // nur, wenn der Nutzer etwas aendert
        public bool Zieht { get; private set; }
        bool still, stumm; double pegel, griff; int pegelHoehe;

        Brush Ton(string name) { return (Brush)FindResource(name); }
        static readonly Typeface Zahl = new Typeface(new FontFamily("pack://application:,,,/schrift/#TonZahl"), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);

        public Regler() { Template = null; Minimum = 0; Maximum = 100; Value = 100; SmallChange = 2; LargeChange = 10; Cursor = Cursors.Hand; }

        double Oben { get { return Math.Round(-10 + (1 - Value / 100) * (ActualHeight - 12)); } }     // Oberkante des Griffs

        protected override void OnRender(DrawingContext d)
        {
            double h = ActualHeight, x = Math.Ceiling(ActualWidth / 2) - 3, y = Oben;
            d.DrawRectangle(Brushes.Transparent, null, new Rect(0, -10, ActualWidth, h + 10));
            d.DrawRoundedRectangle(Ton("fBahn"), null, new Rect(x, 0, 6, h), 2, 2);
            if (pegel > 0 && !stumm)
            {
                double p = Math.Round(h * pegel);
                d.PushClip(new RectangleGeometry(new Rect(x, h - p, 6, p), 2, 2));
                d.DrawRectangle(Ton("fPegel1"), null, new Rect(x, h * .318, 6, h * .682));       // gruen bis -6 dB
                d.DrawRectangle(Ton("fPegel2"), null, new Rect(x, h * .171, 6, h * .147));        // gelb bis -3 dB, darueber rot
                d.DrawRectangle(Ton("fPegel3"), null, new Rect(x, 0, 6, h * .171));
                d.Pop();
            }
            var schatten = Ton("fSchatten"); for (int i = 2; i > -2; i--) d.DrawRoundedRectangle(schatten, null, new Rect(x - 5 - i, y + 4 - i, 16 + 2 * i, 22 + 2 * i), 3, 3);
            d.DrawRoundedRectangle(Ton("fRegler"), null, new Rect(x - 5, y, 16, 22), 2, 2);
            d.DrawRoundedRectangle(Ton("fReglerStrich"), null, new Rect(x - 2, y + 10, 10, 2), 1, 1);
            if (!Zieht) return;
            var t = new FormattedText(Value.ToString("0") + "%", CultureInfo.InvariantCulture, FlowDirection.LeftToRight, Zahl, 12, Ton("fTippText"), null, TextFormattingMode.Ideal, VisualTreeHelper.GetDpi(this).PixelsPerDip);
            d.DrawRoundedRectangle(Ton("fTipp"), null, new Rect(x + 3 - 23, y - 22, 46, 20), 4, 4);
            d.DrawText(t, new Point(x + 3 - t.Width / 2, y - 22 + (20 - t.Height) / 2));
        }

        void Setze(double y) { Value = Math.Round(Math.Max(0, Math.Min(1, 1 - (y - griff + 10) / Math.Max(1, ActualHeight - 12))) * 100); }
        protected override void OnPreviewMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            Focus(); e.Handled = true; if (!CaptureMouse()) return;
            double y = e.GetPosition(this).Y, o = Oben; griff = y >= o && y < o + 22 ? y - o : 11;      // am Griff angefasst: er springt nicht
            Zieht = true; Setze(y); InvalidateVisual();
        }
        protected override void OnMouseMove(MouseEventArgs e) { if (Zieht) Setze(e.GetPosition(this).Y); base.OnMouseMove(e); }
        protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e) { if (Zieht) ReleaseMouseCapture(); e.Handled = true; }
        protected override void OnLostMouseCapture(MouseEventArgs e) { Zieht = false; InvalidateVisual(); base.OnLostMouseCapture(e); }
        protected override void OnValueChanged(double alt, double neu) { base.OnValueChanged(alt, neu); InvalidateVisual(); if (!still && Gezogen != null) Gezogen(neu); }
        public void Rad(MouseWheelEventArgs e) { Value = Math.Max(0, Math.Min(100, Value + (e.Delta > 0 ? 2 : -2))); e.Handled = true; }

        public void Zeigen(double wert, bool istStumm) { still = true; Value = wert; still = false; if (stumm != istStumm) { stumm = istStumm; InvalidateVisual(); } }
        // Neu gezeichnet wird nur, wenn der Pegel um mindestens einen Bildpunkt steigt oder faellt. Mehr sieht man ohnehin nicht.
        public void Pegel(double v)
        {
            double h = ActualHeight; int p = h > 0 ? (int)Math.Round(h * v) : -1;                 // -1: der Regler ist noch nicht ausgemessen, dann wird der Wert immer uebernommen
            if (p >= 0 && p == pegelHoehe) return;
            pegelHoehe = p; pegel = v; if (!stumm) InvalidateVisual();
        }
        internal void Probe(double v) { Zieht = true; Pegel(v); InvalidateVisual(); }              // nur fuer die Pruefbilder
    }

    // Vorleseprogramme und die Sprachsteuerung druecken Knoepfe ueber Windows. WPF setzt dabei nur das Haekchen, ohne dass ein Klick ankommt. Hier ist es dasselbe wie ein Klick mit der Maus.
    sealed class KnopfPeer : ToggleButtonAutomationPeer, IToggleProvider
    {
        readonly Action klick; public KnopfPeer(ToggleButton b, Action k) : base(b) { klick = k; }
        void IToggleProvider.Toggle() { if (IsEnabled()) Owner.Dispatcher.BeginInvoke(DispatcherPriority.Input, klick); }
    }
    sealed class EintragPeer : RadioButtonAutomationPeer, ISelectionItemProvider
    {
        readonly Action klick; public EintragPeer(RadioButton b, Action k) : base(b) { klick = k; }
        void ISelectionItemProvider.Select() { if (IsEnabled()) Owner.Dispatcher.BeginInvoke(DispatcherPriority.Input, klick); }
    }
    public class Schaltknopf : ToggleButton { protected override AutomationPeer OnCreateAutomationPeer() { return new KnopfPeer(this, OnClick); } }

    // Die Zeilen unter dem Kopf: gewaehlte Voreinstellung, gewaehltes Geraet. Ein Klick klappt die Liste auf.
    public sealed class Reihe : Schaltknopf
    {
        public static readonly DependencyProperty TitelProperty = Dp.Neu<string, Reihe>("Titel", ""), KurzProperty = Dp.Neu<string, Reihe>("Kurz", ""), BildProperty = Dp.Neu<Geometry, Reihe>("Bild", null), FarbeProperty = Dp.Neu<Brush, Reihe>("Farbe", Brushes.Transparent),
            KetteProperty = Dp.Neu<int, Reihe>("Kette", 0), FehltProperty = Dp.Neu<bool, Reihe>("Fehlt", false), RandProperty = Dp.Neu<Thickness, Reihe>("Rand", new Thickness(0, 0, 39, 0));
        public string Titel { get { return (string)GetValue(TitelProperty); } set { SetValue(TitelProperty, value); } }
        public string Kurz { get { return (string)GetValue(KurzProperty); } set { SetValue(KurzProperty, value); } }       // der Buchstabe auf der Kachel, wenn es kein Bildchen gibt
        public Geometry Bild { get { return (Geometry)GetValue(BildProperty); } set { SetValue(BildProperty, value); } }       // das Bildchen auf der Kachel, dasselbe wie in SteelSeries
        public Brush Farbe { get { return (Brush)GetValue(FarbeProperty); } set { SetValue(FarbeProperty, value); } }
        public int Kette { get { return (int)GetValue(KetteProperty); } set { SetValue(KetteProperty, value); } }   // 0 keine, 1 alle Kanaele zusammen, 2 verschieden
        public bool Fehlt { get { return (bool)GetValue(FehltProperty); } set { SetValue(FehltProperty, value); } }
        public Thickness Rand { get { return (Thickness)GetValue(RandProperty); } set { SetValue(RandProperty, value); } }       // rechts bleibt Platz fuer die Prozentzahl, Plus und Minus
    }

    // Ein Eintrag in einer aufgeklappten Liste.
    public sealed class Eintrag : RadioButton
    {
        public static readonly DependencyProperty TitelProperty = Dp.Neu<string, Eintrag>("Titel", ""), KurzProperty = Dp.Neu<string, Eintrag>("Kurz", ""), BildProperty = Dp.Neu<Geometry, Eintrag>("Bild", null), FarbeProperty = Dp.Neu<Brush, Eintrag>("Farbe", Brushes.Transparent);
        public string Titel { get { return (string)GetValue(TitelProperty); } set { SetValue(TitelProperty, value); } }
        public string Kurz { get { return (string)GetValue(KurzProperty); } set { SetValue(KurzProperty, value); } }       // der Buchstabe auf der Kachel, wenn es kein Bildchen gibt
        public Geometry Bild { get { return (Geometry)GetValue(BildProperty); } set { SetValue(BildProperty, value); } }       // das Bildchen auf der Kachel, dasselbe wie in SteelSeries
        public Brush Farbe { get { return (Brush)GetValue(FarbeProperty); } set { SetValue(FarbeProperty, value); } }
        public string Id = "";
        protected override AutomationPeer OnCreateAutomationPeer() { return new EintragPeer(this, OnClick); }
    }

    public sealed class Stummknopf : Schaltknopf { }

    // Die Kachel vor einer Voreinstellung, wenn die Bildchen von SteelSeries auf diesem PC nicht zu finden sind (siehe Bildchen.cs):
    // der erste Buchstabe ihres Namens auf einer Farbe, die sich aus dem Namen ergibt. Dieselbe Voreinstellung sieht deshalb immer gleich aus.
    static class Kachel
    {
        static readonly Brush[] Farben = { Farbe.Von("#3F6FD8"), Farbe.Von("#C4622D"), Farbe.Von("#1E8E7A"), Farbe.Von("#B5477F"), Farbe.Von("#7A55CC"), Farbe.Von("#2C86B8"), Farbe.Von("#8F7A22"), Farbe.Von("#C24B4F"), Farbe.Von("#4E8A3C") };
        public static readonly Brush Leer = Farbe.Von("#383E4A");
        public const string Strich = "–";
        public static string Kurz(string name) { foreach (char c in name ?? "") if (char.IsLetterOrDigit(c)) return char.ToUpper(c, CultureInfo.CurrentCulture).ToString(); return Strich; }
        public static Brush Fuer(string name) { uint h = 2166136261; foreach (char c in name ?? "") h = unchecked((h ^ c) * 16777619); return Farben[h % (uint)Farben.Length]; }
    }

    // Schickt beim Ziehen immer nur den neuesten Wert, nie zwei gleichzeitig. So ruckelt nichts und es staut sich nichts.
    sealed class Pumpe
    {
        readonly Action<double> senden; readonly Action<Exception> fehler; readonly Action fertig; double? naechster;
        public bool Laeuft { get; private set; }
        public Pumpe(Action<double> s, Action<Exception> f, Action z) { senden = s; fehler = f; fertig = z; }
        public async void Neu(double v)
        {
            naechster = v; if (Laeuft) return; Laeuft = true;
            while (naechster.HasValue) { double x = naechster.Value; naechster = null; var takt = Task.Delay(30); try { await Task.Run(() => senden(x)); } catch (Exception e) { fehler(e); } await takt; }
            Laeuft = false; fertig();
        }
    }

    // ---------------------------------------------------------------- Das Programm

    // Eine Spalte im Mixer: MASTER (alle Ausgaenge zusammen) oder MIKRO.
    sealed class Spalte
    {
        public bool Mikro; public Regler Laut; public Stummknopf Stumm; public TextBox Zahl; public RepeatButton Plus, Minus; public Reihe Wahl; public StackPanel Liste; public Pumpe Pumpe, ZahlPumpe;
        public string Sig = "", GeraetId = ""; public int GeraetLaut = -1; public double Pegel; public volatile int Wunsch; public volatile string ZahlId; public HashSet<string> Versteckt;
    }

    sealed partial class Steuerung
    {
        readonly Window w; readonly FrameworkElement wurzel, hinweis, inhalt, rahmen, meldungRahmen; readonly TranslateTransform schub;
        readonly TextBlock hinweisTitel, hinweisText, meldung;
        readonly Spalte aus, ein; readonly Reihe klangWahl; readonly StackPanel klangListe;
        readonly Dictionary<Reihe, FrameworkElement> klappen = new Dictionary<Reihe, FrameworkElement>(); readonly Dictionary<Reihe, Panel> listen = new Dictionary<Reihe, Panel>();

        readonly DispatcherTimer takt = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) }, lautTakt = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(125) };
        readonly DispatcherTimer pegelTakt = new DispatcherTimer(DispatcherPriority.Render) { Interval = TimeSpan.FromMilliseconds(33) };
        readonly DispatcherTimer meldungWeg = new DispatcherTimer { Interval = TimeSpan.FromSeconds(7) };
        readonly DispatcherTimer wieder = new DispatcherTimer { Interval = TimeSpan.FromSeconds(5) };
        readonly WinTon.Messer[] messAus = { new WinTon.Messer(), new WinTon.Messer(), new WinTon.Messer(), new WinTon.Messer() }; readonly WinTon.Messer messEin = new WinTon.Messer();
        readonly SemaphoreSlim nacheinander = new SemaphoreSlim(1, 1);

        bool offen, liest, lautLiest, nochmal, klickWarOffen, sortiert; int zuletztZu = Environment.TickCount - 60000, sendet, aenderung, ohneFokus, versuche, halb, bewegt = Environment.TickCount - 60000;
        string sonarMikro = "", sigKlang = ""; Stand stand; Grund grund; List<string> ordnung = OrdnungLesen();

        T F<T>(string name) where T : class { var o = w.FindName(name) as T; if (o == null) throw new InvalidOperationException("Fehlt im Fenster: " + name); return o; }

        public Steuerung()
        {
            Design.Bereit(); using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("Fenster.xaml")) w = (Window)XamlReader.Load(s);
            wurzel = F<FrameworkElement>("Wurzel"); hinweis = F<FrameworkElement>("Hinweis"); inhalt = F<FrameworkElement>("Inhalt"); rahmen = F<FrameworkElement>("Rahmen"); meldungRahmen = F<FrameworkElement>("MeldungRahmen"); schub = F<TranslateTransform>("Schub");
            hinweisTitel = F<TextBlock>("HinweisTitel"); hinweisText = F<TextBlock>("HinweisText"); meldung = F<TextBlock>("Meldung");
            aus = SpalteBauen("Aus", false); ein = SpalteBauen("Ein", true);
            klangWahl = F<Reihe>("KlangWahl"); klangListe = F<StackPanel>("KlangListe"); Klappbar(klangWahl, "KlangKlappe", klangListe);
            EinstellungenBauen(); RueckmeldungBauen();

            w.AddHandler(ButtonBase.ClickEvent, new RoutedEventHandler((o, e) =>
            {
                var b = e.OriginalSource as FrameworkElement; var tag = b == null ? null : b.Tag as string;
                if (tag == "SteelSeries") SteelSeriesOeffnen(); else if (tag == "Scalpello") ScalpelloOeffnen();
            }));
            // Jede halbe Sekunde: ein Fenster ohne Fokus schliessen. Jede Sekunde: den ganzen Stand neu lesen (frueher zwei Mal pro Sekunde, das war die Haelfte der Last).
            // Eigene Aenderungen warten darauf nicht, die lesen sofort neu (Schreiben). Die Lautstaerke laeuft ohnehin ueber den schnellen Takt.
            takt.Tick += (o, e) => { ohneFokus = w.IsActive || rahmen.IsMouseOver ? 0 : ohneFokus + 1; if (ohneFokus > 6) Verstecken(); else if (!Zieht && (++halb & 1) == 0) Auffrischen(); }; lautTakt.Tick += (o, e) => LautAuffrischen(); pegelTakt.Tick += (o, e) => PegelLesen(); meldungWeg.Tick += (o, e) => MeldungWeg();
            wieder.Tick += (o, e) => { if (stand != null || ++versuche > 60) wieder.Stop(); else if (!offen) Auffrischen(); };
            w.Deactivated += (o, e) => { if (offen) { zuletztZu = Environment.TickCount; Verstecken(); } };
            w.PreviewMouseDown += (o, e) => { var r = Offene; if (r != null && !r.IsMouseOver && !klappen[r].IsMouseOver) Aufklappen(null); };
            w.PreviewKeyDown += Taste; w.PreviewKeyUp += (o, e) => { if (wartet != null && wartet.Text.Text != Texte.SchonBelegt) KuerzelZeigen(Keyboard.Modifiers == 0 ? null : Kuerzel.Name(Keyboard.Modifiers, Key.None)); };
            w.Closing += (o, e) => { e.Cancel = !beendet; if (!beendet) Verstecken(); };
        }

        Spalte SpalteBauen(string n, bool mikro)
        {
            var p = new Spalte { Mikro = mikro, Laut = F<Regler>(n + "Laut"), Stumm = F<Stummknopf>(n + "Stumm"), Zahl = F<TextBox>(n + "Zahl"), Wahl = F<Reihe>(n + "Wahl"), Liste = F<StackPanel>(n + "Liste"), Versteckt = new HashSet<string>(Merkzettel.Holen(VerstecktName(mikro)).Split('\t').Where(x => x != "")) };
            p.Pumpe = new Pumpe(v => Sonar.Laut(mikro, v / 100), e => Melden(Texte.LautFehler, e), () => aenderung++);
            p.ZahlPumpe = new Pumpe(v => { if (mikro) WinTon.LautSetzen(p.ZahlId, v / 100); else Lauter.Setzen(p.ZahlId, (int)v); }, e => Melden(Texte.LautFehler, e), () => { aenderung++; Auffrischen(true); });
            if (!mikro) { p.Plus = F<RepeatButton>("AusPlus"); p.Minus = F<RepeatButton>("AusMinus"); p.Plus.Click += (o, e) => ZahlSetzen(p, (p.GeraetLaut / 5 + 1) * 5); p.Minus.Click += (o, e) => ZahlSetzen(p, (p.GeraetLaut - 1) / 5 * 5); Stufen(p); }
            p.Laut.Gezogen += v => LautGeaendert(p, v); p.Stumm.Click += (o, e) => StummSetzen(p, p.Stumm.IsChecked == true);
            F<FrameworkElement>(n + "Flaeche").PreviewMouseWheel += (o, e) => p.Laut.Rad(e);
            Klappbar(p.Wahl, n + "Klappe", p.Liste); Sortierbar(p); ZahlFeld(p); return p;
        }

        void Taste(object o, KeyEventArgs e)
        {
            if (wartet != null) { TasteAufnehmen(e); return; }
            if (e.OriginalSource is TextBox) return;
            if (e.Key == Key.Escape) { e.Handled = true; if (Offene != null) Aufklappen(null); else if (rueckmeldung.IsVisible) Rueckmeldung(false); else if (kuerzelSeite.IsVisible) KuerzelSeite(false); else if (einstellungen.IsVisible) Einstellungen(false); else Verstecken(); }
            else if (wurzel.IsFocused && !einstellungen.IsVisible && (e.Key == Key.Up || e.Key == Key.Down)) { e.Handled = true; aus.Laut.Value += e.Key == Key.Up ? 2 : -2; }   // direkt nach dem Oeffnen: Pfeiltasten = lauter, leiser
        }

        // ---- Start, Symbol unten rechts

        HwndSource symbolFenster; IntPtr symbolBild; int symbolNr; uint leisteNeu; bool beendet, symbolDa; ContextMenu menue; int letzterKlick = Environment.TickCount - 60000, letzterTipp = Environment.TickCount - 60000;
        readonly DispatcherTimer symbolNochmal = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
        const int WM_SYMBOL = 0x8001;

        public void Start(bool gleichZeigen)
        {
            var p = new HwndSourceParameters("SonarMixer Symbol") { WindowStyle = unchecked((int)0x80000000), ExtendedWindowStyle = 0x80, Width = 0, Height = 0 };
            symbolFenster = new HwndSource(p); symbolFenster.AddHook(Haken);
            leisteNeu = RegisterWindowMessage("TaskbarCreated");
            symbolNochmal.Tick += (o, e) => SymbolSetzen(); SymbolSetzen(); Kuerzel.Bereit(symbolFenster.Handle);

            // Einmal unsichtbar aufbauen, damit der erste Klick genauso schnell ist wie jeder andere.
            var h = new WindowInteropHelper(w); h.EnsureHandle();
            SetWindowLongPtr(h.Handle, -20, (IntPtr)((long)GetWindowLongPtr(h.Handle, -20) | 0x80));   // nicht in Alt+Tab zeigen
            wurzel.Opacity = 0; w.ShowActivated = false; w.Left = -20000; w.Top = -20000; w.Show(); w.Hide(); w.ShowActivated = true;

            Warten(@"Local\SonarMixer.Zeigen", Zeigen); Warten(@"Local\SonarMixer.Umschalten", VonAussen); Warten(@"Local\SonarMixer.Wechseln", Wechseln); Warten(@"Local\SonarMixer.Ende", Beenden);
            Auffrischen(); Lauter.Start();
            if (gleichZeigen) Zeigen(); else Speicher();
        }
        Willkommen willkommen;
        void WillkommenZeigen() { willkommen = new Willkommen(w.Resources, false, () => { willkommen = null; if (!beendet) Zeigen(); }); willkommen.Zeigen(); }   // danach geht der Mixer auf

        void Warten(string name, Action tat)
        {
            var e = new EventWaitHandle(false, EventResetMode.AutoReset, name);
            ThreadPool.RegisterWaitForSingleObject(e, (o, t) => w.Dispatcher.BeginInvoke(tat), null, -1, false);
        }

        void SymbolSetzen()
        {
            if (symbolBild == IntPtr.Zero || symbolHell != LeisteHell) { if (symbolBild != IntPtr.Zero) DestroyIcon(symbolBild); symbolHell = LeisteHell; symbolBild = SymbolLaden(GetSystemMetrics(49), symbolHell); }
            var d = SymbolDaten(1 | 2 | 4 | 0x80);
            symbolDa = Shell_NotifyIcon(symbolDa ? 1 : 0, ref d) || Shell_NotifyIcon(1, ref d);
            if (symbolDa) { tippAlt = d.szTip; symbolNochmal.Stop(); d.uVersion = 4; Shell_NotifyIcon(4, ref d); } else symbolNochmal.Start();   // direkt nach dem Anmelden ist die Taskleiste manchmal noch nicht so weit
        }

        NOTIFYICONDATA SymbolDaten(int flags)
        {
            return new NOTIFYICONDATA { cbSize = Marshal.SizeOf(typeof(NOTIFYICONDATA)), hWnd = symbolFenster.Handle, uID = 1, uFlags = flags, uCallbackMessage = WM_SYMBOL, hIcon = symbolBild, szTip = Tipp(), szInfo = "", szInfoTitle = "" };
        }

        string Tipp()
        {
            if (stand == null) return Texte.Name;
            var ids = Sonar.Kanaele.Select(k => Weg(k)).Distinct().ToList();
            var a = stand.Ausgaenge.FirstOrDefault(g => g.Id == ids[0]);
            string t = Texte.TippAusgang + (ids.Count > 1 ? Texte.TippVerschieden : a == null ? Texte.TippKeiner : a.Name) + (stand.Ton.MasterStumm ? Texte.TippStumm : "");
            var m = stand.Eingaenge.FirstOrDefault(g => g.Id == Weg("mic"));
            t += "\n" + Texte.TippEingang + (m == null ? Texte.TippKeiner : m.Name) + (stand.Ton.MikroStumm ? Texte.TippStumm : "");
            return t.Length > 127 ? t.Substring(0, 127) : t;
        }

        // Der Text am Symbol wird der Taskleiste nur gemeldet, wenn er sich geaendert hat. Vorher ging die Meldung bei offenem Fenster zwei Mal pro Sekunde raus.
        string tippAlt;
        void TippSetzen() { if (!symbolDa) return; var d = SymbolDaten(4 | 0x80); if (d.szTip == tippAlt) return; if (Shell_NotifyIcon(1, ref d)) tippAlt = d.szTip; }

        // Ist die Taskleiste hell, bekommt das Symbol dunkle Striche, sonst sieht man sie nicht.
        bool symbolHell; static bool LeisteHell { get { using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize")) return k != null && k.GetValue("SystemUsesLightTheme") as int? == 1; } }

        static IntPtr SymbolLaden(int groesse, bool hell)
        {
            using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream(hell ? "symbol-hell.ico" : "symbol.ico"))
            using (var m = new MemoryStream())
            {
                s.CopyTo(m); var b = m.ToArray(); int n = BitConverter.ToUInt16(b, 4), best = 0, breite = 0;
                for (int i = 0; i < n; i++) { int g = b[6 + 16 * i] == 0 ? 256 : b[6 + 16 * i]; if (breite == 0 || (g >= groesse && (g < breite || breite < groesse))) { best = i; breite = g; } }
                int l = BitConverter.ToInt32(b, 6 + 16 * best + 8), ab = BitConverter.ToInt32(b, 6 + 16 * best + 12);
                var bild = new byte[l]; Array.Copy(b, ab, bild, 0, l);
                return CreateIconFromResourceEx(bild, l, true, 0x30000, groesse, groesse, 0);
            }
        }

        IntPtr Haken(IntPtr h, int msg, IntPtr wp, IntPtr lp, ref bool erledigt)
        {
            if (msg == WM_SYMBOL)
            {
                int was = (int)((long)lp & 0xFFFF); erledigt = true;
                if (was == 0x201) klickWarOffen = offen || Environment.TickCount - zuletztZu < 250;
                else if (was == 0x400 || was == 0x401)                                    // Klick oder Eingabetaste
                {
                    if (was == 0x401 && Environment.TickCount - letzterKlick < 250) return IntPtr.Zero;   // Windows meldet die Taste doppelt
                    letzterKlick = Environment.TickCount; Umschalten();
                }
                else if (was == 0x7B) MenueZeigen();
                else if (was == 0x200 && !offen && Environment.TickCount - letzterTipp > 3000) { letzterTipp = Environment.TickCount; Auffrischen(); }   // Maus drueber: Text aktualisieren
            }
            else if (msg == 0x312) { if ((int)wp == Kuerzel.Wechseln.Nr) Wechseln(); else VonAussen(); }       // die Tastenkuerzel aus den Einstellungen
            else if (msg == 0x1A && symbolDa && symbolHell != LeisteHell) SymbolSetzen();   // Windows wurde auf hell oder dunkel umgestellt
            else if (msg == (int)leisteNeu) { symbolDa = false; SymbolSetzen(); }          // Explorer wurde neu gestartet
            return IntPtr.Zero;
        }

        void Umschalten()
        {
            // Der Klick auf das Symbol schliesst das offene Fenster schon beim Druecken. Dann darf das Loslassen es nicht gleich wieder oeffnen.
            if (offen) Verstecken(); else if (!klickWarOffen && Environment.TickCount - zuletztZu > 350) Zeigen();
            klickWarOffen = false;
        }

        // SonarMixer.exe wurde noch einmal gestartet, zum Beispiel ueber eine Taste an Tastatur oder Maus: auf, und beim naechsten Druck wieder zu.
        void VonAussen() { if (willkommen != null) willkommen.NachVorn(); else if (offen) Verstecken(); else if (Environment.TickCount - zuletztZu > 300) Zeigen(); }

        // ---- Fenster auf und zu

        internal static bool Bewegt { get { return SystemParameters.ClientAreaAnimation; } }

        void Zeigen()
        {
            if (offen) { w.Activate(); return; }
            if (willkommen != null) { willkommen.NachVorn(); return; }
            if (Willkommen.Noetig) { WillkommenZeigen(); return; }                       // beim allerersten Oeffnen kommt zuerst der Startbildschirm, auch wenn das Programm vorher mit Windows gestartet ist
            offen = true; ohneFokus = 0; halb = 0; symbolNr++;
            Platzieren(); w.Show();
            NachVorn(new WindowInteropHelper(w).Handle); w.Activate(); wurzel.Focus();
            var weich = new CubicEase { EasingMode = EasingMode.EaseOut }; var dauer = TimeSpan.FromMilliseconds(Bewegt ? 170 : 0);
            wurzel.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0, 1, dauer) { EasingFunction = weich });
            schub.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(14, 0, dauer) { EasingFunction = weich });
            WinTon.Frisch(); takt.Start(); lautTakt.Start(); pegelTakt.Start(); Auffrischen();
        }

        // Windows laesst nur ein Programm nach vorn, das gerade eine Eingabe bekommen hat. Beim Klick auf das Symbol ist das so, bei einem Start ueber eine Taste nicht.
        // Eine leere Mausmeldung (keine Bewegung, kein Klick) an sich selbst reicht dafuer aus.
        internal static void NachVorn(IntPtr h)
        {
            SetForegroundWindow(h); if (GetForegroundWindow() == h) return;
            var i = new EINGABE(); SendInput(1, ref i, Marshal.SizeOf(typeof(EINGABE))); SetForegroundWindow(h);
        }

        public void Verstecken()
        {
            if (!offen) return;
            offen = false; int nr = ++symbolNr; takt.Stop(); lautTakt.Stop(); pegelTakt.Stop(); foreach (var m in messAus) m.Zu(); messEin.Zu();
            var weg = new DoubleAnimation(0, TimeSpan.FromMilliseconds(Bewegt ? 90 : 0));
            weg.Completed += (o, e) => { if (offen || nr != symbolNr) return; w.Hide(); Aufklappen(null); Einstellungen(false); MeldungWeg(); foreach (var p in new[] { aus, ein }) { p.Pegel = 0; p.Laut.Pegel(0); } Speicher(); };
            wurzel.BeginAnimation(UIElement.OpacityProperty, weg);
        }

        void Platzieren()
        {
            MONITORINFO mi; double f = Bildschirm(out mi);
            int rand = (int)Math.Round(12 * f), b = (int)Math.Round(w.Width * f), h = (int)Math.Round(w.Height * f);
            SetWindowPos(new WindowInteropHelper(w).Handle, (IntPtr)(-1), mi.Arbeit.R - b - rand, mi.Arbeit.B - h - rand, b, h, 0x10);
        }

        // Der Bildschirm, auf dem das Symbol sitzt, und wie stark Windows dort vergroessert.
        double Bildschirm(out MONITORINFO mi)
        {
            RECT r; var id = new NOTIFYICONIDENTIFIER { cbSize = Marshal.SizeOf(typeof(NOTIFYICONIDENTIFIER)), hWnd = symbolFenster.Handle, uID = 1 };
            if (Shell_NotifyIconGetRect(ref id, out r) != 0) { POINT p; GetCursorPos(out p); r = new RECT { L = p.X, T = p.Y, R = p.X + 1, B = p.Y + 1 }; }
            var mon = MonitorFromRect(ref r, 2); mi = new MONITORINFO { cbSize = Marshal.SizeOf(typeof(MONITORINFO)) }; GetMonitorInfo(mon, ref mi);
            uint dx, dy; return GetDpiForMonitor(mon, 0, out dx, out dy) == 0 ? dx / 96.0 : 1;
        }

        // Gibt den Arbeitsspeicher frei, den das Fenster nur beim Zeigen braucht.
        void Speicher()
        {
            var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
            t.Tick += (o, e) => { t.Stop(); if (offen) return; System.Runtime.GCSettings.LargeObjectHeapCompactionMode = System.Runtime.GCLargeObjectHeapCompactionMode.CompactOnce; GC.Collect(); SetProcessWorkingSetSize(GetCurrentProcess(), (IntPtr)(-1), (IntPtr)(-1)); };
            t.Start();
        }

        // ---- Listen: aufklappen, umsortieren

        Reihe Offene { get { return klappen.Keys.FirstOrDefault(r => r.IsChecked == true); } }
        void Klappbar(Reihe r, string klappe, Panel liste) { klappen[r] = F<FrameworkElement>(klappe); listen[r] = liste; r.Click += (o, e) => Aufklappen(r.IsChecked == true ? r : null); }

        void Aufklappen(Reihe r)
        {
            var vorher = Offene; bool taste = InputManager.Current.MostRecentInputDevice is KeyboardDevice;
            foreach (var k in klappen) { k.Key.IsChecked = k.Key == r; k.Value.Visibility = k.Key == r ? Visibility.Visible : Visibility.Collapsed; }
            if (!taste || !offen) return;
            if (r == null) { if (vorher != null) vorher.Focus(); return; }
            var l = listen[r].Children.OfType<Eintrag>().ToList();
            var z = l.FirstOrDefault(x => x.IsChecked == true) ?? l.FirstOrDefault(); if (z != null) w.Dispatcher.BeginInvoke(DispatcherPriority.Input, (Action)(() => z.Focus()));
        }

        // Geraete lassen sich wie in SteelSeries mit der Maus umsortieren. Die Reihenfolge merkt sich das Programm.
        void Sortierbar(Spalte p)
        {
            Eintrag z = null; double von = 0; var l = p.Liste;
            l.PreviewMouseLeftButtonDown += (o, e) => { z = l.Children.OfType<Eintrag>().FirstOrDefault(x => x.IsMouseOver); von = e.GetPosition(l).Y; };
            l.PreviewMouseMove += (o, e) =>
            {
                if (z == null || e.LeftButton != MouseButtonState.Pressed) return;
                double y = e.GetPosition(l).Y; if (!sortiert && Math.Abs(y - von) < 6) return;
                if (!sortiert) { sortiert = true; l.CaptureMouse(); }
                int i = Math.Max(0, Math.Min(l.Children.Count - 1, (int)(y / z.ActualHeight)));
                if (l.Children.IndexOf(z) != i) { l.Children.Remove(z); l.Children.Insert(i, z); }
            };
            l.PreviewMouseLeftButtonUp += (o, e) => { z = null; if (!sortiert) return; e.Handled = true; l.ReleaseMouseCapture(); };
            l.LostMouseCapture += (o, e) =>
            {
                if (!sortiert || e.OriginalSource != l) return;
                sortiert = false; z = null; var neu = l.Children.OfType<Eintrag>().Select(x => x.Id).ToList();
                ordnung = neu.Concat(ordnung.Except(neu)).ToList(); p.Sig = "";
                try { Directory.CreateDirectory(Path.GetDirectoryName(OrdnungDatei)); File.WriteAllLines(OrdnungDatei, ordnung); } catch (Exception f) { Protokoll(f); }
            };
        }
        // Was sich das Programm merkt, liegt beim Nutzer unter %LOCALAPPDATA%\SonarMixer: die Reihenfolge der Geraete und das Fehlerprotokoll.
        internal static string Ablage(string datei) { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SonarMixer", datei); }
        static string OrdnungDatei { get { return Ablage("device-order.txt"); } }
        static List<string> OrdnungLesen() { try { return File.Exists(OrdnungDatei) ? File.ReadAllLines(OrdnungDatei).ToList() : new List<string>(); } catch (Exception e) { Protokoll(e); return new List<string>(); } }

        // ---- Lesen und anzeigen

        async void Auffrischen(bool muss = false)
        {
            if (liest) { nochmal |= muss; return; }
            liest = true; int nr = aenderung; Stand s = null; var g = Grund.Fehler; Exception fehler = null;
            try { s = await Task.Run(() => { var x = Sonar.Lesen(); if (sonarMikro == "") sonarMikro = WinTon.SonarGeraet(1, "Microphone"); return x; }); }
            catch (SonarFehlt e) { g = e.Grund; if (g == Grund.Fehler) fehler = e; }
            catch (Exception e) { fehler = e; }
            liest = false;
            if (fehler != null) Protokoll(fehler);
            if (s == null) { sonarMikro = ""; Hinweis(g); }
            else if (nr == aenderung && sendet == 0) { if (stand == null) Lauter.Wecken(); GeraetMerken(s); Anwenden(s); }       // sonst gerade selbst umgestellt, der gelesene Stand ist schon alt
            if (nochmal) { nochmal = false; Auffrischen(); }
        }

        // Dazwischen nur die Lautstaerken: acht Mal pro Sekunde, und 30 Mal, solange sich etwas bewegt. So geht der Regler fluessig mit, wenn man ihn in SteelSeries zieht.
        bool Zieht { get { return aus.Laut.Zieht || ein.Laut.Zieht; } }
        async void LautAuffrischen()
        {
            if (liest || lautLiest || stand == null || sendet > 0 || Zieht) return;
            lautLiest = true; int nr = aenderung; Lautstand t = null;
            try { t = await Task.Run(() => Sonar.LautLesen()); } catch (Exception) { }        // ein echter Fehler zeigt sich gleich beim naechsten vollen Durchgang
            lautLiest = false;
            if (t == null || nr != aenderung || sendet > 0 || stand == null || !offen) return;
            if (Math.Abs(t.Master - stand.Ton.Master) > .001 || Math.Abs(t.Mikro - stand.Ton.Mikro) > .001) bewegt = Environment.TickCount;
            stand.Ton = t; LautAnwenden();
            var schritt = TimeSpan.FromMilliseconds(Environment.TickCount - bewegt < 1500 ? 33 : 125); if (lautTakt.Interval != schritt) lautTakt.Interval = schritt;
        }
        void LautAnwenden()
        {
            var t = stand.Ton; if (!aus.Laut.Zieht && !aus.Pumpe.Laeuft) LautZeigen(aus, t.Master * 100, t.MasterStumm); if (!ein.Laut.Zieht && !ein.Pumpe.Laeuft) LautZeigen(ein, t.Mikro * 100, t.MikroStumm);
        }

        string Weg(string kanal) { string v; return stand != null && stand.Wege.TryGetValue(kanal, out v) ? v : ""; }
        List<string> AusWege { get { return Sonar.Kanaele.Select(Weg).Distinct(StringComparer.OrdinalIgnoreCase).ToList(); } }

        public void Anwenden(Stand s)
        {
            stand = s; versuche = 0; wieder.Stop(); hinweis.Visibility = Visibility.Collapsed; inhalt.Visibility = Visibility.Visible;
            SpalteZeigen(aus, s.Ausgaenge, AusWege);
            SpalteZeigen(ein, s.Eingaenge, new List<string> { Weg("mic") }); LautAnwenden();

            // Voreinstellungen: nur die Favoriten, neueste zuerst, so wie Sonar selbst sie zeigt
            var favoriten = s.Profile.Where(p => p.Favorit).OrderByDescending(p => p.Platz).ToList();
            if (Neu(ref sigKlang, string.Join("\n", favoriten.Select(p => p.Id + p.Name + p.Bild)) + "|"))
            {
                klangListe.Children.Clear();
                foreach (var p in favoriten) { var k = Profilbilder.Fuer(p); var z = new Eintrag { Style = (Style)w.FindResource("ProfilEintrag"), Id = p.Id, Titel = p.Name, Bild = k.Bild, Kurz = k.Kurz, Farbe = k.Farbe }; AutomationProperties.SetName(z, p.Name); z.Click += (o, e) => ProfilWaehlen(z); klangListe.Children.Add(z); }
                if (favoriten.Count == 0) klangListe.Children.Add(new TextBlock { Text = Texte.KeineFavoriten, Margin = new Thickness(5, 6, 0, 6), FontFamily = (FontFamily)w.FindResource("Leicht"), FontSize = 12, Foreground = (Brush)w.FindResource("fLeise") });
            }
            foreach (var z in klangListe.Children.OfType<Eintrag>()) z.IsChecked = z.Id == s.ProfilId;
            var pr = s.Profile.FirstOrDefault(p => p.Id == s.ProfilId);
            var gewaehlt = Profilbilder.Fuer(pr); klangWahl.Bild = gewaehlt.Bild; klangWahl.Kurz = gewaehlt.Kurz; klangWahl.Farbe = gewaehlt.Farbe;
            Beschriften(klangWahl, pr == null ? Texte.KeineVoreinstellung : pr.Name, Texte.VoreinstellungMikro);

            if (offen) { var wege = AusWege; for (int i = 0; i < messAus.Length; i++) messAus[i].Auf(i < wege.Count ? wege[i] : ""); messEin.Auf(sonarMikro); }
            TippSetzen();
        }

        void SpalteZeigen(Spalte p, List<Geraet> geraete, List<string> wege)
        {
            var alle = geraete.Where(g => g.Aktiv).OrderBy(g => { int i = ordnung.IndexOf(g.Id); return i < 0 ? 999 : i; }).ToList();
            var da = alle.Where(g => !p.Versteckt.Contains(g.Voll) || wege.Contains(g.Id, StringComparer.OrdinalIgnoreCase)).ToList(); if (da.Count == 0) da = alle;       // nie eine leere Liste, sonst bekaeme man die ausgeblendeten nicht zurueck
            if (!sortiert && Neu(ref p.Sig, string.Join("\n", da.Select(g => g.Id + g.Voll)) + "|"))
            {
                p.Liste.Children.Clear();
                foreach (var g in da)
                {
                    var z = new Eintrag { Style = (Style)w.FindResource("GeraeteEintrag"), Id = g.Id, Titel = Kurzname(g, da) }; string voll = g.Voll; AutomationProperties.SetName(z, voll); p.Liste.Children.Add(z);
                    z.Click += (o, e) => Umstellen(p, z); z.ContextMenuOpening += (o, e) => { e.Handled = true; GeraeteMenue(p, z, voll, e.CursorLeft >= 0); };
                }
            }
            var jetzt = wege.Count == 1 ? geraete.FirstOrDefault(g => string.Equals(g.Id, wege[0], StringComparison.OrdinalIgnoreCase)) : null;
            foreach (Eintrag z in p.Liste.Children) { z.IsChecked = jetzt != null && z.Id == jetzt.Id; z.ToolTip = AutomationProperties.GetName(z) + (z.IsChecked == true ? "" : "\n" + Texte.RechtsAusblenden); }
            p.Wahl.Kette = p.Mikro ? 0 : wege.Count == 1 ? 1 : 2; p.Wahl.Fehlt = jetzt != null && !jetzt.Aktiv;
            Beschriften(p.Wahl, wege.Count > 1 ? Texte.Verschiedene : jetzt == null ? Texte.KeinGeraet : p.Wahl.Fehlt ? Texte.GeraetWaehlen : Kurzname(jetzt, da), p.Mikro ? Texte.ArtMikrofon : Texte.ArtAusgang);
            if (jetzt != null) p.Wahl.ToolTip = p.Wahl.Fehlt ? string.Format(Texte.NichtVerbunden, jetzt.Voll) : jetzt.Voll;
            string id = jetzt != null && jetzt.Aktiv ? jetzt.Id : ""; if (id == p.GeraetId && p.ZahlPumpe.Laeuft) return;       // die Zahl wird gerade verstellt, der gelesene Wert ist schon alt
            p.GeraetId = id; p.GeraetLaut = id == "" || jetzt.Laut < 0 ? -1 : p.Mikro ? (int)Math.Round(jetzt.Laut * 100) : Lauter.Prozent(jetzt); ZahlZeigen(p);
        }

        // Hat jemand seinem Geraet in Windows einen eigenen Namen gegeben, reicht der. Der Zusatz in Klammern (meist der Treiber) steht nur dabei,
        // wenn man ihn zum Unterscheiden braucht: bei Namen von Windows wie "Lautsprecher", oder wenn zwei Geraete gleich heissen.
        static string Kurzname(Geraet g, List<Geraet> alle) { return g.Eigen && alle.Count(x => x.Name == g.Name) < 2 ? g.Name : g.Voll; }

        // Rechtsklick auf ein Geraet: ausblenden, oder die ausgeblendeten wieder zeigen. Gemerkt wird der Name. Die Nummer taugt dafuer nicht, Monitore bekommen von der Grafikkarte immer wieder neue.
        static string VerstecktName(bool mikro) { return mikro ? "hidden-inputs" : "hidden-outputs"; }
        void GeraeteMenue(Spalte p, Eintrag z, string voll, bool maus)
        {
            var m = new ContextMenu { Style = (Style)w.FindResource("Menue"), PlacementTarget = z, Placement = maus ? PlacementMode.MousePoint : PlacementMode.Bottom };
            Action<string, Action> punkt = (text, tat) => { var x = new MenuItem { Header = text, Style = (Style)w.FindResource("Punkt") }; x.Click += (o, e) => { tat(); Merkzettel.Setzen(VerstecktName(p.Mikro), string.Join("\t", p.Versteckt)); if (stand != null) Anwenden(stand); }; m.Items.Add(x); };
            if (z.IsChecked != true) punkt(Texte.Ausblenden, () => p.Versteckt.Add(voll));                     // das gewaehlte bleibt immer stehen
            if (p.Versteckt.Count > 0) punkt(string.Format(Texte.WiederZeigen, p.Versteckt.Count), p.Versteckt.Clear);
            if (m.Items.Count > 0) m.IsOpen = true;
        }

        static bool Neu(ref string alt, string neu) { if (alt == neu) return false; alt = neu; return true; }
        static void Beschriften(Reihe r, string titel, string art) { r.Titel = titel; r.ToolTip = titel; AutomationProperties.SetName(r, art + ": " + titel); }

        static void LautZeigen(Spalte p, double v, bool stumm)
        {
            p.Laut.Zeigen(Math.Round(v), stumm); p.Stumm.IsChecked = stumm;
            AutomationProperties.SetName(p.Stumm, p.Mikro ? (stumm ? Texte.MikroAn : Texte.MikroStumm) : (stumm ? Texte.MasterAn : Texte.MasterStumm));
        }

        void Hinweis(Grund g)
        {
            grund = g; stand = null; aus.Sig = ein.Sig = sigKlang = ""; Aufklappen(null); TippSetzen();
            string t = Texte.AusTitel, x = Texte.AusText;
            if (g == Grund.Startet) { t = Texte.StartetTitel; x = Texte.StartetText; }
            if (g == Grund.SonarAus) { t = Texte.SonarAusTitel; x = Texte.SonarAusText; }
            if (g == Grund.Streamer) { t = Texte.StreamerTitel; x = Texte.StreamerText; }
            if (g == Grund.Fehler) { t = Texte.FehlerTitel; x = Texte.FehlerText; }
            hinweisTitel.Text = t; hinweisText.Text = x;
            hinweis.Visibility = Visibility.Visible; inhalt.Visibility = Visibility.Collapsed; if (versuche <= 60 && !wieder.IsEnabled) wieder.Start();
        }
        public void HinweisZeigen(Grund g) { Hinweis(g); }

        void PegelLesen()
        {
            float hoch = 0; for (int i = 0; i < messAus.Length; i++) hoch = Math.Max(hoch, messAus[i].Wert());
            aus.Pegel = Math.Max(0, Math.Max(Skala(hoch), aus.Pegel - .03)); ein.Pegel = Math.Max(0, Math.Max(Skala(messEin.Wert()), ein.Pegel - .03));
            aus.Laut.Pegel(aus.Pegel); ein.Laut.Pegel(ein.Pegel);
        }
        static double Skala(float p) { return p <= .001f ? 0 : Math.Max(0, Math.Min(1, (20 * Math.Log10(p) + 60) / 60)); }

        // ---- Umstellen

        // Jede Aenderung laeuft hier durch: eine nach der anderen, neben dem Fenster her, danach wird der echte Stand neu gelesen.
        async void Schreiben(string fehlertext, Action tat)
        {
            aenderung++; sendet++; Exception fehler = null;
            await nacheinander.WaitAsync();
            try { await Task.Run(tat); } catch (Exception e) { fehler = e; } finally { nacheinander.Release(); }
            sendet--; aenderung++;
            if (fehler != null) Melden(fehlertext, fehler);
            Auffrischen(true);
        }

        void Umstellen(Spalte p, Eintrag z)
        {
            Aufklappen(null); if (z.Id == p.GeraetId) return;
            int nr = ++p.Wunsch; string id = z.Id; bool mikro = p.Mikro;
            p.Wahl.Kette = mikro ? 0 : 1; p.Wahl.Fehlt = false; Beschriften(p.Wahl, z.Titel, mikro ? Texte.ArtMikrofon : Texte.ArtAusgang); p.GeraetId = ""; p.GeraetLaut = -1; p.Zahl.Visibility = Visibility.Collapsed;
            Schreiben(string.Format(Texte.NichtErreichbar, z.Titel), () => { if (nr != p.Wunsch) return; if (mikro) Sonar.Eingang(id); else Sonar.Ausgang(id); });   // schnell hintereinander geklickt: nur der letzte zaehlt
        }

        void ProfilWaehlen(Eintrag z)
        {
            Aufklappen(null); if (stand != null && z.Id == stand.ProfilId) return;
            string id = z.Id; klangWahl.Bild = z.Bild; klangWahl.Kurz = z.Kurz; klangWahl.Farbe = z.Farbe; Beschriften(klangWahl, z.Titel, Texte.VoreinstellungMikro);
            Schreiben(Texte.ProfilFehler, () => Sonar.ProfilWaehlen(id));
        }

        void LautGeaendert(Spalte p, double v)
        {
            aenderung++; bool warStumm = p.Stumm.IsChecked == true; p.Pumpe.Neu(v);
            if (warStumm) StummSetzen(p, false);                       // wer am Regler zieht, will wieder etwas hoeren
        }

        void StummSetzen(Spalte p, bool an)
        {
            bool mikro = p.Mikro; LautZeigen(p, p.Laut.Value, an);
            Schreiben(mikro ? Texte.MikroFehler : Texte.TonFehler, () => Sonar.Stumm(mikro, an));
        }

        // Die Prozentzahl neben dem Geraet: anklicken, Zahl tippen, Eingabetaste. Bei den Ausgaengen gehen auch Plus und Minus, und ueber 100 % geht es weiter bis 200 % (Lauter.cs).
        void ZahlFeld(Spalte p)
        {
            var t = p.Zahl; bool verwerfen = false;
            t.PreviewMouseLeftButtonDown += (o, e) => { if (!t.IsKeyboardFocused) { t.Focus(); e.Handled = true; } };
            t.GotKeyboardFocus += (o, e) => { verwerfen = false; t.Text = t.Text.TrimEnd('%'); t.SelectAll(); };
            t.PreviewTextInput += (o, e) => e.Handled = !e.Text.All(char.IsDigit);
            DataObject.AddPastingHandler(t, (o, e) => e.CancelCommand());
            t.PreviewKeyDown += (o, e) => { if (e.Key == Key.Space) e.Handled = true; if (e.Key != Key.Enter && e.Key != Key.Escape) return; e.Handled = true; verwerfen = e.Key == Key.Escape; wurzel.Focus(); };
            t.LostKeyboardFocus += (o, e) =>
            {
                int v; if (!verwerfen && int.TryParse(t.Text, out v)) ZahlSetzen(p, v);
                ZahlZeigen(p);
            };
        }
        void ZahlSetzen(Spalte p, int v)
        {
            v = Math.Min(!p.Mikro && Lauter.Moeglich ? Lauter.Hoechstens : 100, v); if (p.GeraetId == "" || v == p.GeraetLaut) return;
            aenderung++; p.GeraetLaut = v; p.ZahlId = p.GeraetId; p.ZahlPumpe.Neu(v); ZahlZeigen(p);
        }
        // Plus ist immer da, Minus nur, wenn man es braucht: ueber 100 %, und solange die Maus an der Zahl ist. So bleibt sonst mehr Platz fuer den Namen.
        void Stufen(Spalte p)
        {
            foreach (var f in new FrameworkElement[] { p.Zahl, p.Plus, p.Minus }) { f.MouseEnter += (o, e) => ZahlZeigen(p); f.MouseLeave += (o, e) => { if (p.Plus.IsKeyboardFocused || p.Minus.IsKeyboardFocused) wurzel.Focus(); ZahlZeigen(p); }; }       // danach gehoeren die Pfeiltasten wieder dem Regler
            p.Minus.LostKeyboardFocus += (o, e) => ZahlZeigen(p);
        }
        void ZahlZeigen(Spalte p)
        {
            int v = p.GeraetLaut; if (!p.Zahl.IsKeyboardFocused) { p.Zahl.Text = v + "%"; p.Zahl.Visibility = v < 0 ? Visibility.Collapsed : Visibility.Visible; }
            if (p.Mikro) return;
            bool plus = v >= 0 && Lauter.Moeglich, minus = plus && (v > 100 || p.Zahl.IsMouseOver || p.Plus.IsMouseOver || p.Minus.IsMouseOver || p.Minus.IsKeyboardFocused);
            p.Plus.Visibility = plus ? Visibility.Visible : Visibility.Collapsed; p.Minus.Visibility = minus ? Visibility.Visible : Visibility.Collapsed; p.Plus.IsEnabled = v < Lauter.Hoechstens;
            p.Zahl.Margin = new Thickness(0, 0, plus ? 22 : 0, 0); p.Wahl.Rand = new Thickness(0, 0, minus ? 83 : plus ? 59 : 39, 0);       // die Zahl steht genau in der Mitte zwischen Minus und Plus
            if (v > 100) p.Zahl.SetResourceReference(Control.ForegroundProperty, "fText"); else p.Zahl.ClearValue(Control.ForegroundProperty);
        }

        void Melden(string text, Exception e) { Protokoll(e); meldung.Text = text; meldungRahmen.Visibility = Visibility.Visible; meldungWeg.Stop(); meldungWeg.Start(); }
        void MeldungWeg() { meldungWeg.Stop(); meldungRahmen.Visibility = Visibility.Collapsed; }

        // ---- Menue, SteelSeries, Ende

        ContextMenu MenueBauen()
        {
            var m = new ContextMenu { Style = (Style)w.FindResource("Menue"), Placement = PlacementMode.MousePoint }; var s = (Style)w.FindResource("Punkt");
            var a = new MenuItem { Header = Texte.Oeffnen, Style = s }; a.Click += (o, e) => SteelSeriesOeffnen();
            var n = new MenuItem { Header = Texte.Einstellungen, Style = s }; n.Click += (o, e) => { if (willkommen != null) { willkommen.NachVorn(); return; } Zeigen(); Einstellungen(true); };
            var z = new MenuItem { Header = Texte.Beenden, Style = s }; z.Click += (o, e) => Beenden();
            m.Items.Add(a); m.Items.Add(n); m.Items.Add(z); return m;
        }

        void MenueZeigen()
        {
            if (offen) Verstecken();
            if (menue == null) menue = MenueBauen();
            menue.IsOpen = true;
            var q = PresentationSource.FromVisual(menue) as HwndSource; if (q == null) return;
            NachVorn(q.Handle); menue.Focus();                                             // sonst reagiert es nicht auf Esc und Pfeiltasten
            bool vorn = false; var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(150) };
            t.Tick += (o, e) => { bool jetzt = GetForegroundWindow() == q.Handle; if (!menue.IsOpen || vorn && !jetzt) { t.Stop(); menue.IsOpen = false; } vorn |= jetzt; };   // woanders hingeklickt: zu
            t.Start();
        }

        const string Run = @"Software\Microsoft\Windows\CurrentVersion\Run"; static string AutostartZeile { get { return "\"" + Ich + "\" --start"; } }
        static string Ich { get { return Assembly.GetExecutingAssembly().Location; } }
        static bool Autostart
        {
            get { using (var k = Registry.CurrentUser.OpenSubKey(Run)) return k != null && string.Equals(k.GetValue("SonarMixer") as string, AutostartZeile, StringComparison.OrdinalIgnoreCase); }
            set { using (var k = Registry.CurrentUser.CreateSubKey(Run)) if (value) k.SetValue("SonarMixer", AutostartZeile); else k.DeleteValue("SonarMixer", false); }
        }

        internal static string SteelSeriesProgramm { get { return Path.Combine(Environment.GetEnvironmentVariable("ProgramW6432") ?? @"C:\Program Files", @"SteelSeries\GG\SteelSeriesGG.exe"); } }
        void SteelSeriesOeffnen()
        {
            string l = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms), @"SteelSeries\SteelSeries GG\SteelSeries GG.lnk");
            try { Programm.AllowSetForegroundWindow(-1); Process.Start(new ProcessStartInfo(File.Exists(l) ? l : SteelSeriesProgramm) { UseShellExecute = true }); Verstecken(); } catch (Exception f) { Melden(Texte.StartFehler, f); }
        }

        internal static void ScalpelloOeffnen() { try { Process.Start(new ProcessStartInfo("https://scalpello.de/#kontakt") { UseShellExecute = true }); } catch (Exception e) { Protokoll(e); } }

        public void Abmelden() { beendet = true; Lauter.Ende(); }
        void Beenden()
        {
            beendet = true; var d = SymbolDaten(0); Shell_NotifyIcon(2, ref d); Lauter.Ende(); Application.Current.Shutdown();
        }

        public static void Protokoll(Exception e)
        {
            try
            {
                string f = Ablage("errors.log"); Directory.CreateDirectory(Path.GetDirectoryName(f));
                if (File.Exists(f) && new FileInfo(f).Length > 60000) File.Delete(f);
                File.AppendAllText(f, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) + "  " + e.GetType().Name + ": " + e.Message + (e is SonarFehlt ? "" : "\r\n" + e.StackTrace) + "\r\n");
            }
            catch (Exception) { }                                        // Protokoll ist nur ein Hinweis, darf nie stoeren
        }

        // ---- Bilder: zeichnet das Fenster in eine Datei, ohne es zu zeigen. "mal" 2 gibt die doppelte Aufloesung.
        //      probe: der Master-Regler wird gerade gezogen (mit Prozent-Blase). pegel: es laeuft gerade Ton.

        public void Bild(string datei, string auf = "", double probe = -1, double mal = 1, double pegel = -1)
        {
            Aufklappen(auf == "aus" ? aus.Wahl : auf == "ein" ? ein.Wahl : auf == "klang" ? klangWahl : auf == "sprache" ? spracheWahl : null); Fertig(w);
            wurzel.Opacity = 1; var g = new Size(w.Width, w.Height); wurzel.Measure(g); wurzel.Arrange(new Rect(g));
            if (probe >= 0) { aus.Laut.Probe(probe); ein.Laut.Pegel(probe); } else if (pegel >= 0) { aus.Laut.Pegel(pegel); ein.Laut.Pegel(pegel * .7); }
            wurzel.UpdateLayout(); Malen(wurzel, g, mal, datei);
        }

        // Ohne sichtbares Fenster holt WPF die Texte erst, wenn gerade nichts anderes ansteht. Darauf wird hier gewartet.
        internal static void Fertig(Window w) { w.Dispatcher.Invoke(DispatcherPriority.ContextIdle, (Action)(() => { })); }

        public void EinstellungenBild(string datei, string auf, double mal) { Einstellungen(true); Bild(datei, auf, -1, mal); }
        public void MenueBild(string datei, double mal) { var m = MenueBauen(); m.Measure(new Size(600, 600)); m.Arrange(new Rect(m.DesiredSize)); m.UpdateLayout(); Malen(m, m.DesiredSize, mal, datei); }
        public void WillkommenBild(string datei, int nr, double mal, bool demo, bool ganz) { new Willkommen(w.Resources, demo, null).Bild(datei, nr, mal, ganz); }

        internal static void Malen(Visual was, Size g, double mal, string datei)
        {
            var r = new RenderTargetBitmap((int)Math.Round(g.Width * mal), (int)Math.Round(g.Height * mal), 96 * mal, 96 * mal, PixelFormats.Pbgra32); r.Render(was);
            var p = new PngBitmapEncoder(); p.Frames.Add(BitmapFrame.Create(r)); using (var s = File.Create(datei)) p.Save(s);
        }

        // ---- Windows-Funktionen

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct NOTIFYICONDATA
        {
            public int cbSize; public IntPtr hWnd; public int uID, uFlags, uCallbackMessage; public IntPtr hIcon;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string szTip; public int dwState, dwStateMask;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string szInfo; public int uVersion;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)] public string szInfoTitle; public int dwInfoFlags; public Guid guidItem; public IntPtr hBalloonIcon;
        }
        [StructLayout(LayoutKind.Sequential)] struct NOTIFYICONIDENTIFIER { public int cbSize; public IntPtr hWnd; public int uID; public Guid guidItem; }
        [StructLayout(LayoutKind.Sequential)] struct RECT { public int L, T, R, B; }
        [StructLayout(LayoutKind.Sequential)] struct POINT { public int X, Y; }
        [StructLayout(LayoutKind.Sequential)] struct MONITORINFO { public int cbSize; public RECT Ganz, Arbeit; public int dwFlags; }

        [DllImport("shell32.dll", CharSet = CharSet.Unicode, EntryPoint = "Shell_NotifyIconW")] static extern bool Shell_NotifyIcon(int was, ref NOTIFYICONDATA d);
        [DllImport("shell32.dll")] static extern int Shell_NotifyIconGetRect(ref NOTIFYICONIDENTIFIER id, out RECT r);
        [DllImport("user32.dll")] static extern IntPtr CreateIconFromResourceEx(byte[] b, int l, bool icon, int ver, int cx, int cy, int flags);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern uint RegisterWindowMessage(string s);
        [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr h);
        [DllImport("user32.dll")] static extern int GetSystemMetrics(int i);
        [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [StructLayout(LayoutKind.Explicit, Size = 40)] struct EINGABE { [FieldOffset(0)] public int Art; }      // alles 0 = Maus, keine Bewegung
        [DllImport("user32.dll")] static extern uint SendInput(int n, ref EINGABE i, int groesse);
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr nach, int x, int y, int b, int ho, int f);
        [DllImport("user32.dll")] static extern bool GetCursorPos(out POINT p);
        [DllImport("user32.dll")] static extern IntPtr MonitorFromRect(ref RECT r, int f);
        [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "GetMonitorInfoW")] static extern bool GetMonitorInfo(IntPtr m, ref MONITORINFO i);
        [DllImport("shcore.dll")] static extern int GetDpiForMonitor(IntPtr m, int art, out uint x, out uint y);
        [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")] static extern IntPtr GetWindowLongPtr(IntPtr h, int i);
        [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")] static extern IntPtr SetWindowLongPtr(IntPtr h, int i, IntPtr v);
        [DllImport("kernel32.dll")] static extern bool SetProcessWorkingSetSize(IntPtr p, IntPtr min, IntPtr max);
        [DllImport("kernel32.dll")] static extern IntPtr GetCurrentProcess();
    }

    static partial class Programm
    {
        // Schalter:  --start             im Hintergrund starten, nur das Symbol neben der Uhr (so startet es mit Windows)
        //            --show              das Fenster zeigen. Ohne Schalter: zeigen, und beim naechsten Aufruf wieder verstecken
        //            --switch            den laufenden Mixer den Ausgang wechseln lassen, wie mit dem Tastenkuerzel
        //            --quit              den laufenden Mixer beenden
        //            --lang de           Sprache nur fuer diesen Start: en, de, es, fr oder pt
        //            --screenshots <Ordner> [demo] [light] [2x]     Bilder des Fensters schreiben (demo: mit ausgedachten Geraeten, ohne SteelSeries; light: helles Design)
        //            --measure <Sekunden> <Datei> [...]     messen, was das Programm an Rechenzeit und Speicher braucht (siehe Probe.cs)
        static readonly string[] Schalter = { "--start", "--show", "--switch", "--quit", "--lang", "--screenshots", "--measure" };

        [STAThread]
        static int Main(string[] a)
        {
            foreach (var x in a) if (x.StartsWith("--", StringComparison.Ordinal) && Array.IndexOf(Schalter, x) < 0) return 2;   // unbekannter Schalter: lieber nichts tun, als das Fenster umzuschalten
            if (a.Length > 0 && a[0] == "--quit") { Signal(@"Local\SonarMixer.Ende"); return 0; }
            if (a.Length > 0 && a[0] == "--switch") { Signal(@"Local\SonarMixer.Wechseln"); return 0; }
            if (a.Length > 0 && a[0] == "--screenshots") return a.Length > 1 ? Bilder(a[1], Array.IndexOf(a, "demo") > 1, Array.IndexOf(a, "light") > 1, Array.IndexOf(a, "2x") > 1 ? 2 : 1) : 2;
            if (a.Length > 0 && a[0] == "--measure") return a.Length > 2 ? ProbeLauf(a[1], a[2]) : 2;
            bool neu;
            using (var einmal = new Mutex(true, @"Local\SonarMixer", out neu))
            {
                // Laeuft schon: nur Bescheid geben. Der Fenster-Teil steht extra, damit er dafuer gar nicht erst geladen wird und die Taste sofort wirkt.
                if (!neu) { AllowSetForegroundWindow(-1); if (Array.IndexOf(a, "--start") < 0) Signal(Array.IndexOf(a, "--show") < 0 ? @"Local\SonarMixer.Umschalten" : @"Local\SonarMixer.Zeigen"); return 0; }
                Laufen(Array.IndexOf(a, "--start") < 0); GC.KeepAlive(einmal);
            }
            return 0;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        static void Laufen(bool gleichZeigen)
        {
                RenderOptions.ProcessRenderMode = RenderMode.SoftwareOnly;            // spart Speicher und Grafikkarte, fuer das kleine Fenster reicht der Prozessor locker
                var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
                app.DispatcherUnhandledException += (s, e) => { Steuerung.Protokoll(e.Exception); e.Handled = true; };
                AppDomain.CurrentDomain.UnhandledException += (s, e) => Steuerung.Protokoll(e.ExceptionObject as Exception ?? new Exception("unbekannt"));
                Steuerung st = null; app.SessionEnding += (s, e) => { if (st != null) st.Abmelden(); };
                app.Startup += (s, e) => { st = new Steuerung(); st.Start(gleichZeigen); };       // erst hier, sonst laufen Antworten auf dem falschen Faden ein
                app.Run();
        }

        [DllImport("user32.dll")] internal static extern bool AllowSetForegroundWindow(int pid);
        static void Signal(string name) { EventWaitHandle e; if (EventWaitHandle.TryOpenExisting(name, out e)) using (e) e.Set(); }

        // Schreibt Bilder in einen Ordner: das Fenster, mit jeder Liste offen und in den Sonderfaellen, die Seiten vom Startbildschirm, die Einstellungen und die Seite "Idee oder Problem". Liest nur, stellt nichts um und sendet nichts.
        [MethodImpl(MethodImplOptions.NoInlining)]
        static int Bilder(string ordner, bool demo, bool hell, double mal)
        {
            new Application(); Design.Anwenden(hell); Directory.CreateDirectory(ordner); if (demo) Profilbilder.Laden(); Post.Vorfuehren = demo; Func<string, string> n = x => Path.Combine(ordner, x + ".png"); Steuerung f;
            Func<Stand> lies = () => demo ? Demo() : Sonar.Lesen(); double ton = demo ? .62 : -1;
            Action<Stand, string, string, double, double> zeig = (s, name, auf, probe, pegel) => { f = new Steuerung(); f.Anwenden(s); f.Bild(n(name), auf, probe, mal, pegel); };
            zeig(lies(), "1-main", "", -1, ton); zeig(lies(), "2-outputs", "aus", -1, -1); zeig(lies(), "3-inputs", "ein", -1, -1); zeig(lies(), "4-presets", "klang", -1, -1);
            var v = lies(); v.Wege["chat"] = v.Ausgaenge.Last().Id; v.Ton.MasterStumm = v.Ton.MikroStumm = true; v.Ton.Master = .42; zeig(v, "5-mixed-muted", "", -1, -1);
            v = lies(); v.Eingaenge.First(g => g.Id == v.Wege["mic"]).Aktiv = false; v.Ton.Master = .85; zeig(v, "6-missing-dragging", "", .9, -1);
            f = new Steuerung(); f.HinweisZeigen(Grund.Aus); f.Bild(n("7-not-running"), "", -1, mal); f = new Steuerung(); f.HinweisZeigen(Grund.Startet); f.Bild(n("8-starting"), "", -1, mal);
            for (int i = 0; i < 5; i++) f.WillkommenBild(n(i < 4 ? "9-welcome-" + (i + 1) : "9-welcome-confetti"), Math.Min(i, 3), mal, demo, i == 4);
            f = new Steuerung(); f.Anwenden(lies()); f.EinstellungenBild(n("10-settings"), "", mal); f.EinstellungenBild(n("11-language"), "sprache", mal); f.MenueBild(n("12-menu"), mal);
            f = new Steuerung(); f.Anwenden(lies()); f.RueckmeldungBild(n("13-feedback"), mal, demo ? Texte.RueckBeispiel : ""); f = new Steuerung(); f.Anwenden(lies()); f.RueckmeldungBild(n("14-feedback-empty"), mal, ""); f.FlugBild(n("15-feedback-sent"), mal, Flieger.Fertig);
            if (demo) Kuerzel.Wechseln.Belegen(new KeyGesture(Key.S, ModifierKeys.Control | ModifierKeys.Alt)); f = new Steuerung(); f.Anwenden(lies()); f.KuerzelBild(n("16-shortcuts"), mal); f.AnzeigeBild(n("17-switched"), mal);
            return 0;
        }

        // Ein ausgedachter Stand fuer die Bilder: zeigt das Fenster, ohne dass SteelSeries laeuft und ohne die Geraete dieses PCs.
        static Stand Demo()
        {
            var s = new Stand { ProfilId = "p1", Ton = new Lautstand { Master = .72, Mikro = .85 } }; Lauter.Zeigen("a1", 40);
            s.Ausgaenge.Add(new Geraet { Id = "a1", Name = Texte.Kopfhoerer, Detail = "USB", Laut = 1 });
            s.Ausgaenge.Add(new Geraet { Id = "a2", Name = Texte.Lautsprecher, Detail = "High Definition Audio" });
            s.Ausgaenge.Add(new Geraet { Id = "a3", Name = "Monitor", Detail = "HDMI" });
            s.Ausgaenge.Add(new Geraet { Id = "a4", Name = Texte.Kopfhoerer, Detail = "Bluetooth" });
            s.Eingaenge.Add(new Geraet { Id = "e1", Name = Texte.ArtMikrofon, Detail = "USB Audio", Laut = .8 });
            s.Eingaenge.Add(new Geraet { Id = "e2", Name = Texte.ArtMikrofon, Detail = "Webcam" });
            foreach (var k in Sonar.Kanaele) s.Wege[k] = "a1"; s.Wege["mic"] = "e1";
            string[] namen = { "Stream", Texte.T("Meeting", "Besprechung", "Reunión", "Réunion", "Reunião"), "Podcast", Texte.T("Night", "Nacht", "Noche", "Nuit", "Noite") };
            string[] bilder = { "14.svg", "30.svg", "22.svg", "sonar.svg" };          // so, wie jemand sie sich in Sonar fuer eigene Voreinstellungen aussuchen wuerde. Die letzte hat das Zeichen von Sonar
            for (int i = 0; i < namen.Length; i++) s.Profile.Add(new Profil { Id = "p" + i, Name = namen[i], Bild = bilder[i], Favorit = true, Platz = namen.Length - i });
            return s;
        }
    }
}
