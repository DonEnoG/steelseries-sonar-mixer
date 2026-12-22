// Mixer for SteelSeries Sonar: der Startbildschirm. Ein Intro und vier kurze Seiten, nur beim allerersten Start. Danach kommt er nur noch, wenn man ihn in den Einstellungen aufruft.
using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using Path = System.IO.Path;

namespace SonarMixer
{
    sealed class Willkommen
    {
        readonly Window w; readonly FrameworkElement wurzel, teile, innen, kasten, kastenGrund, erklaerung, titel; readonly Border karte, blitz, tafel, balken, flut; readonly ScaleTransform kastenMass; readonly TranslateTransform kastenWeg, blaettern; readonly EllipseGeometry flutKreis;
        readonly UIElement[] seiten; readonly FrameworkElement[] dank; readonly Rectangle[] striche; readonly Button weiter, zurueck; readonly FrameworkElement[] aufViolett; readonly Image symbol; readonly Gesicht gesicht; readonly Konfetti papier;
        int seite; bool schliesst;
        T F<T>(string name) where T : class { return (T)w.FindName(name); }

        public static bool Noetig { get { return Merkzettel.Holen("welcome") != "done"; } }

        // stile: die Stile aus Fenster.xaml. demo: fuer Bilder, ohne das Logo von SteelSeries und mit fester Uhrzeit. fertig: kommt nach dem Schliessen, egal auf welchem Weg.
        public Willkommen(ResourceDictionary stile, bool demo, Action fertig)
        {
            Application.Current.Resources.MergedDictionaries.Add(stile);
            try { using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("Willkommen.xaml")) w = (Window)XamlReader.Load(s); } finally { Application.Current.Resources.MergedDictionaries.Remove(stile); }
            wurzel = F<FrameworkElement>("Wurzel"); teile = F<FrameworkElement>("Teile"); innen = F<FrameworkElement>("Innen"); kasten = F<FrameworkElement>("Kasten"); kastenGrund = F<FrameworkElement>("KastenGrund"); erklaerung = F<FrameworkElement>("Erklaerung"); titel = F<FrameworkElement>("Titelzeile");
            karte = F<Border>("Karte"); blitz = F<Border>("Blitz"); tafel = F<Border>("Tafel"); balken = F<Border>("Balken"); flut = F<Border>("Flut"); kastenMass = F<ScaleTransform>("KastenMass"); kastenWeg = F<TranslateTransform>("KastenWeg"); blaettern = F<TranslateTransform>("Blaettern"); flutKreis = F<EllipseGeometry>("FlutKreis");
            seiten = F<Panel>("Seiten").Children.Cast<UIElement>().ToArray(); striche = F<Panel>("Striche").Children.Cast<Rectangle>().ToArray(); weiter = F<Button>("Weiter"); zurueck = F<Button>("Zurueck"); symbol = F<Image>("Symbol"); gesicht = F<Gesicht>("Gesicht"); papier = F<Konfetti>("Papier");
            dank = F<Panel>("Dank").Children.Cast<FrameworkElement>().Where(x => x != gesicht).Concat(new FrameworkElement[] { F<Button>("Seite") }).ToArray(); foreach (var x in dank) x.RenderTransform = new TranslateTransform();
            aufViolett = new FrameworkElement[] { zurueck, F<Button>("Zu"), weiter };

            var logo = demo ? null : Logo();
            if (logo != null) F<Image>("Logo").Source = logo; else F<UIElement>("Eigenes").Visibility = Visibility.Visible;
            var zeit = demo ? new DateTime(2026, 12, 22, 14, 32, 0) : DateTime.Now; var land = demo ? CultureInfo.CreateSpecificCulture(Texte.Codes[Texte.Nr]) : CultureInfo.CurrentCulture;
            F<TextBlock>("Uhr").Text = zeit.ToString("t", land); F<TextBlock>("Datum").Text = zeit.ToString("d", land);

            weiter.Click += (o, e) => { if (seite == 0 && ablauf != null) Anhalten(); else if (seite < seiten.Length - 1) Blaettern(1); else Schliessen(); };      // im Intro: Enter ueberspringt
            zurueck.Click += (o, e) => Blaettern(-1);
            F<Button>("Zu").Click += (o, e) => Schliessen();
            gesicht.MouseLeftButtonDown += (o, e) => { e.Handled = true; Abspielen(t => Danke(t + Gesicht.Knall - 40), DankeEnde - Gesicht.Knall + 40); };
            F<Button>("Seite").Click += (o, e) => Steuerung.ScalpelloOeffnen();
            w.PreviewKeyDown += (o, e) => { if (e.Key == Key.Right && seite < seiten.Length - 1) { e.Handled = true; Blaettern(1); } else if ((e.Key == Key.Left || e.Key == Key.Back) && seite > 0) { e.Handled = true; Blaettern(-1); } };
            wurzel.MouseLeftButtonDown += (o, e) => { if (seite == 0 && ablauf != null) Anhalten(); else w.DragMove(); };      // ueberall anfassen und verschieben
            w.DpiChanged += (o, e) => SymbolSetzen(e.NewDpi.DpiScaleX);
            w.Closed += (o, e) => { Merkzettel.Setzen("welcome", "done"); if (fertig != null) fertig(); };
            Zeichnen();
        }

        public void Zeigen()
        {
            var h = new WindowInteropHelper(w); h.EnsureHandle(); SymbolSetzen(VisualTreeHelper.GetDpi(w).DpiScaleX);
            Intro(0); w.Show(); NachVorn(); weiter.Focus(); Abspielen(Intro, IntroEnde);
        }

        public void NachVorn() { if (w.WindowState == WindowState.Minimized) w.WindowState = WindowState.Normal; Steuerung.NachVorn(new WindowInteropHelper(w).Handle); w.Activate(); }

        // ---- Bewegung. Intro und Dankesseite haengen nur an der Zeit in Millisekunden, so laesst sich jedes Bild auch einzeln zeichnen.

        Action<double> ablauf; double ende; TimeSpan? seit;
        void Abspielen(Action<double> was, double ms) { Anhalten(); if (!Steuerung.Bewegt) { was(ms); return; } ablauf = was; ende = ms; seit = null; was(0); CompositionTarget.Rendering += Takt; }
        void Takt(object o, EventArgs e) { var jetzt = ((RenderingEventArgs)e).RenderingTime; if (seit == null) seit = jetzt; double t = (jetzt - seit.Value).TotalMilliseconds; if (t >= ende) Anhalten(); else ablauf(t); }
        void Anhalten() { if (ablauf == null) return; CompositionTarget.Rendering -= Takt; var was = ablauf; ablauf = null; was(ende); }      // springt ans Ende

        // Ein kleines Rechteck mitten im Bildschirm: Violett geht auf, die dunkle Tafel folgt, dann das Logo und der Name. Unten laeuft ein Balken.
        // Ist er voll, waechst das Rechteck zur ersten Seite, und aus dem Balken wird der Knopf.
        internal const double IntroEnde = 2400;
        internal void Intro(double t)
        {
            double auf = Verlauf.Raus(t, 0, 320), zu = Verlauf.Raus(t, 150, 520), logo = Verlauf.Raus(t, 320, 760), name = Verlauf.Raus(t, 460, 880), lauf = Verlauf.Beides(t, 600, 1640), gross = Verlauf.Beides(t, 1640, 2160), rest = Verlauf.Raus(t, 2040, IntroEnde);
            double b = Verlauf.Misch(320, 406, gross) * auf, h = Verlauf.Misch(180, 417, gross), rand = 8 * gross, seitlich = Math.Max(rand, b / 2 * (1 - zu)); bool da = gross == 1;
            karte.UseLayoutRounding = da; karte.Width = b; karte.Height = h; innen.Clip = da ? null : new RectangleGeometry(new Rect(0, 0, b, h), 8, 8);
            blitz.Visibility = zu < 1 ? Visibility.Visible : Visibility.Hidden; tafel.Margin = new Thickness(seitlich, rand, seitlich, 60 * gross); tafel.CornerRadius = new CornerRadius(4 * gross);
            balken.Visibility = lauf > 0 && rest < 1 ? Visibility.Visible : Visibility.Hidden; balken.Width = (b - 2 * rand) * lauf; balken.Height = Verlauf.Misch(3, 44, gross); balken.Margin = new Thickness(rand, 0, 0, rand); balken.CornerRadius = new CornerRadius(4 * gross);
            kasten.Opacity = logo; kastenGrund.Opacity = Design.Hell ? 1 : gross; kastenWeg.Y = Verlauf.Misch(94.5, 0, gross); kastenMass.ScaleX = kastenMass.ScaleY = Verlauf.Misch(Design.Hell ? 1.3 : 1.8, 1, gross) * Verlauf.Misch(1.35, 1, logo);
            titel.Opacity = name; ((TranslateTransform)titel.RenderTransform).Y = Verlauf.Misch(91.5, 0, gross) + Verlauf.Misch(10, 0, name);
            erklaerung.Opacity = teile.Opacity = rest; teile.IsHitTestVisible = rest == 1;
        }

        // Die letzte Seite: Violett laeuft vom Knopf aus ueber den oberen Teil der Tafel, das Gesicht findet sich, Konfetti. Darunter kommt die Zeile mit dem Foto.
        internal const double DankeEnde = Gesicht.Knall + Konfetti.Dauer;
        internal void Danke(double t)
        {
            flutKreis.RadiusX = flutKreis.RadiusY = 430 * Verlauf.Raus(t, 0, 460); gesicht.Zeit = t; papier.Zeit = t >= DankeEnde ? -1 : t - Gesicht.Knall;
            for (int i = 0; i < dank.Length; i++) { double x = Verlauf.Raus(t, 160 + 90 * i, 520 + 90 * i); dank[i].Opacity = x; ((TranslateTransform)dank[i].RenderTransform).Y = 14 * (1 - x); }
        }

        void Blaettern(int um)
        {
            Anhalten(); seite += um; Zeichnen(); weiter.Focus(); if (seite == seiten.Length - 1) Abspielen(Danke, DankeEnde); else papier.Zeit = -1;
            if (seite < seiten.Length - 1) Bewegen(seiten[seite], blaettern, TranslateTransform.XProperty, 14 * um, 170);
        }

        void Zeichnen()
        {
            for (int i = 0; i < seiten.Length; i++) { seiten[i].Visibility = i == seite ? Visibility.Visible : Visibility.Hidden; striche[i].SetResourceReference(Shape.FillProperty, i == seite ? "fViolett" : "fAuswahl"); }
            zurueck.Visibility = seite > 0 ? Visibility.Visible : Visibility.Hidden; flut.Visibility = seite == seiten.Length - 1 ? Visibility.Visible : Visibility.Hidden; Faerben(seite == seiten.Length - 1); weiter.Content = seite < seiten.Length - 1 ? Texte.Weiter : Texte.MixerOeffnen;
        }

        // Auf Violett brauchen die beiden Ecken andere Farben, und der Knopf wird orange. Die Striche stehen auf der Tafel und behalten ihre Farben.
        static readonly string[] Bunt = { "fLeise", "#FFFFFF", "fText", "#FFFFFF", "fRad", "#6476E8", "fViolett", "#FFFFFF", "fAuswahl", "#7F8FF0", "fKnopf", "#FAA630", "fKnopfHell", "#FFB850", "fKnopfTief", "#E8931F", "fKnopfText", "#171F24", "fKnopfTextHell", "#171F24", "fKnopfTextTief", "#171F24" };
        void Faerben(bool an) { foreach (var x in aufViolett) for (int i = 0; i < Bunt.Length; i += 2) if (an) x.Resources[Bunt[i]] = Farbe.Von(Bunt[i + 1]); else x.Resources.Remove(Bunt[i]); }

        static void Bewegen(UIElement was, TranslateTransform wohin, DependencyProperty achse, double von, int ms)
        {
            var weich = new CubicEase { EasingMode = EasingMode.EaseOut }; var dauer = TimeSpan.FromMilliseconds(Steuerung.Bewegt ? ms : 0);
            was.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0, 1, dauer) { EasingFunction = weich }); wohin.BeginAnimation(achse, new DoubleAnimation(von, 0, dauer) { EasingFunction = weich });
        }

        void Schliessen()
        {
            if (schliesst) return; schliesst = true;
            var weg = new DoubleAnimation(0, TimeSpan.FromMilliseconds(Steuerung.Bewegt ? 90 : 0)); weg.Completed += (o, e) => w.Close();
            wurzel.BeginAnimation(UIElement.OpacityProperty, weg);
        }

        // Das Symbol in der gezeichneten Taskleiste ist dasselbe Bild wie das echte, in der Groesse fuer diesen Bildschirm.
        void SymbolSetzen(double mal)
        {
            using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream(Design.Hell ? "symbol-hell.ico" : "symbol.ico"))
            {
                var b = new IconBitmapDecoder(s, BitmapCreateOptions.None, BitmapCacheOption.OnLoad).Frames.OrderBy(f => f.PixelWidth).ToList();
                symbol.Source = b.FirstOrDefault(f => f.PixelWidth >= Math.Round(16 * mal)) ?? b.Last();
            }
        }

        // Das Logo holt sich das Fenster aus dem SteelSeries GG, das auf diesem PC installiert ist. Dem Projekt liegt keine Datei von SteelSeries bei.
        static ImageSource Logo()
        {
            try
            {
                var h = new IntPtr[1]; var id = new uint[1];
                if (PrivateExtractIcons(Steuerung.SteelSeriesProgramm, 0, 256, 256, h, id, 1, 0) != 1 || h[0] == IntPtr.Zero) return null;
                try { var b = Imaging.CreateBitmapSourceFromHIcon(h[0], Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions()); b.Freeze(); return b; } finally { DestroyIcon(h[0]); }
            }
            catch (Exception e) { Steuerung.Protokoll(e); return null; }
        }

        // Nur die Karte, ohne den durchsichtigen Rand. ganz: mit Rand, da ist auch das Konfetti neben der Karte zu sehen.
        public void Bild(string datei, int nr, double mal, bool ganz = false)
        {
            seite = nr; Zeichnen(); SymbolSetzen(mal); if (nr == seiten.Length - 1) Danke(Gesicht.Knall + 420);
            Steuerung.Fertig(w); var g = ganz ? new Size(w.Width, w.Height) : new Size(406, 417); wurzel.Measure(g); wurzel.Arrange(new Rect(g)); wurzel.UpdateLayout(); Steuerung.Malen(wurzel, g, mal, datei);
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "PrivateExtractIconsW")] static extern uint PrivateExtractIcons(string datei, int nr, int b, int h, IntPtr[] symbole, uint[] ids, uint anzahl, uint art);
        [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr h);
    }
}
