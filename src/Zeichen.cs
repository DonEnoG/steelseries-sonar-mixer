// Mixer for SteelSeries Sonar: die Symbole im Fenster. Alle selbst gezeichnet, aus Linien, Boegen und Kreisen, und so frei wie der uebrige Quelltext.
// Hinter jedem Symbol steht das Feld, in dem es gezeichnet ist, und wie es gemalt wird: als Linie mit runden Enden, als Flaeche oder beides.
using System.Reflection;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace SonarMixer
{
    // Das Foto vom Entwickler, in den Einstellungen und auf der letzten Seite vom Startbildschirm. Es wird erst geladen, wenn es zum ersten Mal zu sehen ist. Es steht nicht unter der MIT-Lizenz, siehe README.md.
    public static class Foto
    {
        static BitmapSource bild;
        public static ImageSource Bild { get { if (bild == null) using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("foto.jpg")) { bild = BitmapFrame.Create(s, BitmapCreateOptions.None, BitmapCacheOption.OnLoad); bild.Freeze(); } return bild; } }
    }

    public static class Zeichen
    {
        public static Geometry G(params string[] p) { Geometry g; if (p.Length == 1) g = Geometry.Parse(p[0]); else { var h = new GeometryGroup { FillRule = FillRule.Nonzero }; foreach (var x in p) h.Children.Add(Geometry.Parse(x)); g = h; } g.Freeze(); return g; }

        // Drei Schieberegler. Die Bahnen sind Linien, die Knoepfe gefuellte Kaestchen, dazwischen bleibt eine Luecke.
        public static readonly Geometry Regler = G("M4 2V10.1M4 19.9V22M12 2V3.1M12 12.9V22M20 2V8.1M20 17.9V22", "M1.5 13.5h5v3h-5zM9.5 6.5h5v3h-5zM17.5 11.5h5v3h-5z");   // 24 x 24, Flaeche und Linie 2

        // Mikrofon: Kapsel, Buegel, Stiel.
        public static readonly Geometry Mikro = G("M12 3a2.5 2.5 0 0 0-2.5 2.5v5.5a2.5 2.5 0 0 0 5 0V5.5A2.5 2.5 0 0 0 12 3z", "M6 11a6 6 0 0 0 12 0", "M12 17v4");   // 24 x 24, Linie 2

        // Lautsprecher mit einer Welle, und derselbe Lautsprecher mit einem Kreuz. Die Welle laeuft hin und auf derselben Bahn zurueck,
        // so bleibt sie beim Fuellen eine Linie und wird keine Flaeche.
        public static readonly Geometry Laut = G("M1 4.4h2.1l2.9-2.4v8l-2.9-2.4h-2.1z", "M8.3 3.6a3.4 3.4 0 0 1 0 4.8a3.4 3.4 0 0 0 0-4.8z");   // 10.3 x 12, Flaeche und Linie 1.2
        public static readonly Geometry Stumm = G("M1 4.4h2.1l2.9-2.4v8l-2.9-2.4h-2.1z", "M8.6 4.2l3.6 3.6M12.2 4.2l-3.6 3.6");   // 13.2 x 12, Flaeche und Linie 1.2

        // Zahnrad mit acht Zaehnen, ausgerechnet: Radius aussen 5,6, am Zahngrund 4,15, Loch 1,9.
        public static readonly Geometry Zahnrad = G("M4.93 1.99L5.17 0.46A5.6 5.6 0 0 1 6.83 0.46L7.07 1.99A4.15 4.15 0 0 1 8.08 2.41L9.33 1.5A5.6 5.6 0 0 1 10.5 2.67L9.59 3.92A4.15 4.15 0 0 1 10.01 4.93L11.54 5.17A5.6 5.6 0 0 1 11.54 6.83L10.01 7.07A4.15 4.15 0 0 1 9.59 8.07L10.5 9.33A5.6 5.6 0 0 1 9.33 10.5L8.08 9.59A4.15 4.15 0 0 1 7.07 10.01L6.83 11.54A5.6 5.6 0 0 1 5.17 11.54L4.93 10.01A4.15 4.15 0 0 1 3.93 9.59L2.67 10.5A5.6 5.6 0 0 1 1.5 9.33L2.41 8.07A4.15 4.15 0 0 1 1.99 7.07L0.46 6.83A5.6 5.6 0 0 1 0.46 5.17L1.99 4.93A4.15 4.15 0 0 1 2.41 3.93L1.5 2.67A5.6 5.6 0 0 1 2.67 1.5L3.92 2.41A4.15 4.15 0 0 1 4.93 1.99ZM7.9 6A1.9 1.9 0 1 0 4.1 6A1.9 1.9 0 1 0 7.9 6Z");   // 12 x 12, Flaeche

        // Zwei Kettenglieder mit Steg: alle vier Kanaele haengen am selben Geraet. Ohne Steg und mit Schraegstrich: sie haengen an verschiedenen.
        public static readonly Geometry Kette = G("M5.7 1H4a3 3 0 0 0 0 6h1.7", "M8.3 1H10a3 3 0 0 1 0 6H8.3", "M5 4h4");   // 14 x 8, Linie 1.3
        public static readonly Geometry Getrennt = G("M4.4 3H4a3 3 0 0 0 0 6h.4", "M9.6 3H10a3 3 0 0 1 0 6h-.4", "M5.6 10.9L8.4 1.1");   // 14 x 12, Linie 1.3

        // Sechs Punkte: hier laesst sich die Zeile anfassen und verschieben.
        public static readonly Geometry Griff = G("M.75 2a1.25 1.25 0 1 0 2.5 0a1.25 1.25 0 1 0-2.5 0zM4.75 2a1.25 1.25 0 1 0 2.5 0a1.25 1.25 0 1 0-2.5 0zM.75 6a1.25 1.25 0 1 0 2.5 0a1.25 1.25 0 1 0-2.5 0zM4.75 6a1.25 1.25 0 1 0 2.5 0a1.25 1.25 0 1 0-2.5 0zM.75 10a1.25 1.25 0 1 0 2.5 0a1.25 1.25 0 1 0-2.5 0zM4.75 10a1.25 1.25 0 1 0 2.5 0a1.25 1.25 0 1 0-2.5 0z");   // 8 x 12, Flaeche

        // Warndreieck mit Ausrufezeichen.
        public static readonly Geometry Warnung = G("M10 2.5L18.2 17.3H1.8z", "M10 8v3.6", "M10 14.7v.01");   // 20 x 20, Linie 2

        // Einstellungen und Startbildschirm: zurueck, weiter, schliessen, der kleine Pfeil der Taskleiste, Mauszeiger, das Laecheln, die Bahnen im Programmsymbol.
        public static readonly Geometry Links = G("M7 1L3 5L7 9"), Rechts = G("M3 1L7 5L3 9"), Unten = G("M1 1L5 5L9 1");   // 10 x 10, Linie 1.4
        public static readonly Geometry Kreuz = G("M1 1L9 9M9 1L1 9");   // 10 x 10, Linie 1.4
        public static readonly Geometry Plus = G("M5 1V9M1 5H9"), Minus = G("M1 5H9");   // 10 x 10, Linie 1.4
        public static readonly Geometry Winkel = G("M1 5L5 1L9 5");   // 10 x 6, Linie 1.4
        public static readonly Geometry Zeiger = G("M1 1V14.6L4.4 11.6L6.6 16.8L9 15.8L6.8 10.7H11.2z");   // 12 x 18, Flaeche und Linie 1
        public static readonly Geometry Laecheln = G("M19 37C22 46.7 42 46.7 45 37");   // 64 x 64, Linie 4
        public static readonly Geometry Bahnen = G("M20 20V10a10 10 0 0 1 20 0V20z", "M20 80H40V130a10 10 0 0 1-20 0z", "M100 60V10a10 10 0 0 1 20 0V60z", "M100 120H120V130a10 10 0 0 1-20 0z");   // 140 x 140, Flaeche

        // Haken im Menue.
        public static readonly Geometry Haken = G("M5 12.6l4.4 4.4L19 7.4");   // 24 x 24, Linie 2.4
    }
}
