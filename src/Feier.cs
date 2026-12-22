// Mixer for SteelSeries Sonar: das Gesicht und das Konfetti auf der letzten Seite vom Startbildschirm.
// Beide haengen nur an der Zeit. Laeuft nichts mehr, wird auch nichts mehr gezeichnet.
using System;
using System.Windows;
using System.Windows.Media;

namespace SonarMixer
{
    // Zwei Regler wie im Mixer. Sie schieben sich zurecht, werden zu Augen, und darunter waechst ein Lachen. Gezeichnet auf 120 x 96.
    public sealed class Gesicht : FrameworkElement
    {
        static readonly Brush Weiss = Farbe.Von("#FFFFFF"), Bahn = Farbe.Von("#4DFFFFFF"), Violett = Farbe.Von("#4B60DF");
        double zeit;                                              // in Millisekunden
        public const double Knall = 800, Ende = 1300;             // ab "Knall" lacht es und das Konfetti fliegt
        public double Zeit { set { zeit = value; InvalidateVisual(); } }

        protected override Size MeasureOverride(Size s) { return new Size(120, 96); }
        protected override void OnRender(DrawingContext d)
        {
            d.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, 120, 96));                                  // damit man es anklicken kann
            double da = Verlauf.Raus(zeit, 60, 320), s = Verlauf.Teil(zeit, 120, 700), froh = Verlauf.Raus(zeit, Knall - 60, Knall + 120), lachen = Verlauf.Beides(zeit, 560, Knall + 60);
            double h = Verlauf.Teil(zeit, Knall - 40, Ende), huepf = 1 + .16 * Math.Sin(Math.PI * Math.Min(1, h * 1.6)) * (1 - h);
            d.PushTransform(new ScaleTransform(huepf, huepf, 60, 56));
            for (int i = 0; i < 2; i++)
            {
                double x = i == 0 ? 34 : 86, y = 31 + (i == 0 ? 21 : -21) * (1 - s) * Math.Cos(2.4 * Math.PI * s);
                d.DrawRoundedRectangle(Bahn, null, new Rect(x - 3, 31 - 31 * da, 6, 62 * da), 3, 3);
                d.PushOpacity(da); d.DrawRoundedRectangle(Weiss, null, new Rect(x - 12, y - 16, 24, 32), 4, 4); d.Pop();
                var g = new StreamGeometry(); using (var c = g.Open()) { c.BeginFigure(new Point(x - 6.5, y + 3.2 * froh), false, false); c.QuadraticBezierTo(new Point(x, y - 6.8 * froh), new Point(x + 6.5, y + 3.2 * froh), true, false); }
                d.DrawGeometry(null, Stift(Violett, 3.4), g);
            }
            if (lachen > 0)
            {
                var g = new StreamGeometry();
                using (var c = g.Open()) for (int i = 0; i <= 28; i++) { double u = .5 + (i / 28.0 - .5) * lachen, v = 1 - u; var p = new Point(v * v * v * 34 + 3 * v * v * u * 41 + 3 * v * u * u * 79 + u * u * u * 86, v * v * v * 72 + 3 * v * v * u * 93 + 3 * v * u * u * 93 + u * u * u * 72); if (i == 0) c.BeginFigure(p, false, false); else c.LineTo(p, true, true); }
                d.DrawGeometry(null, Stift(Weiss, 7), g);
            }
            d.Pop();
        }
        static Pen Stift(Brush b, double dick) { return new Pen(b, dick) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round }; }
    }

    // Buntes Papier: fliegt aus der Mitte hoch, wird von der Luft gebremst, trudelt herunter und verschwindet.
    public sealed class Konfetti : FrameworkElement
    {
        struct Blatt { public double Vx, Vy, B, H, Winkel, Dreh, Kipp, Kippen, Dauer; public Brush Farbe; }
        static readonly Brush[] Bunt = { Farbe.Von("#FAA630"), Farbe.Von("#F2F4F9"), Farbe.Von("#A7B2FF"), Farbe.Von("#02DDBC"), Farbe.Von("#FF5359") };
        const double Luft = 2.4, Schwer = 820; public const double Dauer = 2600;
        readonly Blatt[] alle = new Blatt[120]; double zeit = -1;
        public double Hoch { get; set; }                          // so weit ueber der Mitte geht es los
        public double Zeit { set { if (zeit < 0 && value < 0) return; zeit = value; InvalidateVisual(); } }      // in Millisekunden seit dem Knall, unter 0: nichts da

        public Konfetti()
        {
            var z = new Random(11); IsHitTestVisible = false;
            for (int i = 0; i < alle.Length; i++)
            {
                double w = (-90 + (z.NextDouble() + z.NextDouble() - 1) * 105) * Math.PI / 180, v = 330 + 850 * Math.Sqrt(z.NextDouble()); bool lang = z.Next(3) > 0;
                alle[i] = new Blatt { Vx = Math.Cos(w) * v, Vy = Math.Sin(w) * v, B = lang ? 4 + 2 * z.NextDouble() : 7, H = lang ? 10 + 4 * z.NextDouble() : 7, Winkel = z.NextDouble() * 360, Dreh = (z.NextDouble() - .5) * 420, Kipp = z.NextDouble() * 6, Kippen = 5 + 8 * z.NextDouble(), Dauer = Dauer * (.62 + .38 * z.NextDouble()), Farbe = Bunt[i % Bunt.Length] };
            }
        }

        protected override void OnRender(DrawingContext d)
        {
            if (zeit < 0) return;
            double t = zeit / 1000, a = (1 - Math.Exp(-Luft * t)) / Luft, x = ActualWidth / 2, y = ActualHeight / 2 - Hoch;
            foreach (var b in alle)
            {
                double mass = Math.Min(1, (b.Dauer - zeit) / 380) * Math.Min(1, zeit / 60); if (mass <= 0) continue;
                var m = Matrix.Identity; m.Scale(mass, mass * Math.Cos(b.Kipp + b.Kippen * t)); m.Rotate(b.Winkel + b.Dreh * t);
                m.Translate(x + b.Vx * a, y + (b.Vy - Schwer / Luft) * a + Schwer / Luft * t);
                d.PushTransform(new MatrixTransform(m)); d.DrawRectangle(b.Farbe, null, new Rect(-b.B / 2, -b.H / 2, b.B, b.H)); d.Pop();
            }
        }
    }

    // Wie weit ist etwas zwischen zwei Zeitpunkten, von 0 bis 1. Raus: schnell los, sanft an. Beides: sanft los, sanft an.
    static class Verlauf
    {
        public static double Teil(double t, double von, double bis) { return Math.Max(0, Math.Min(1, (t - von) / (bis - von))); }
        public static double Raus(double t, double von, double bis) { double x = 1 - Teil(t, von, bis); return 1 - x * x * x; }
        public static double Beides(double t, double von, double bis) { double x = Teil(t, von, bis); return x < .5 ? 4 * x * x * x : 1 - Math.Pow(2 - 2 * x, 3) / 2; }
        public static double Misch(double a, double b, double x) { return a + (b - a) * x; }
    }
}
