// Mixer for SteelSeries Sonar: liest die Antworten von SteelSeries (JSON), ohne dafuer die grosse Web-Bibliothek von .NET zu laden.
// Das spart beim Start Rechenzeit und danach Arbeitsspeicher.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace SonarMixer
{
    // Objekt -> Dictionary<string, object>, Liste -> object[], dazu string, double, bool und null.
    public sealed class JsonLeser
    {
        readonly string s; int i;
        JsonLeser(string text) { s = text; }

        public static object Lesen(string text)
        {
            var l = new JsonLeser(text ?? ""); l.Leer();
            if (l.i == l.s.Length) return null;                                    // leere Antwort
            object w = l.Wert(0); l.Leer();
            if (l.i != l.s.Length) throw l.Falsch("Text nach dem Ende");
            return w;
        }

        FormatException Falsch(string was) { return new FormatException("JSON: " + was + " an Stelle " + i); }
        void Leer() { while (i < s.Length && (s[i] == ' ' || s[i] == '\n' || s[i] == '\r' || s[i] == '\t')) i++; }
        char Jetzt() { if (i >= s.Length) throw Falsch("zu frueh zu Ende"); return s[i]; }
        void Wort(string w) { if (string.CompareOrdinal(s, i, w, 0, w.Length) != 0) throw Falsch("unbekanntes Wort"); i += w.Length; }

        object Wert(int tiefe)
        {
            if (tiefe > 200) throw Falsch("zu tief verschachtelt");
            Leer();
            switch (Jetzt())
            {
                case '{':
                    {
                        var d = new Dictionary<string, object>(); i++; Leer();
                        if (Jetzt() == '}') { i++; return d; }
                        for (;;)
                        {
                            Leer(); if (Jetzt() != '"') throw Falsch("Name erwartet");
                            string k = Text(); Leer(); if (Jetzt() != ':') throw Falsch("Doppelpunkt erwartet"); i++;
                            d[k] = Wert(tiefe + 1); Leer();
                            char c = Jetzt(); i++; if (c == '}') return d; if (c != ',') { i--; throw Falsch("Komma erwartet"); }
                        }
                    }
                case '[':
                    {
                        var l = new List<object>(); i++; Leer();
                        if (Jetzt() == ']') { i++; return l.ToArray(); }
                        for (;;)
                        {
                            l.Add(Wert(tiefe + 1)); Leer();
                            char c = Jetzt(); i++; if (c == ']') return l.ToArray(); if (c != ',') { i--; throw Falsch("Komma erwartet"); }
                        }
                    }
                case '"': return Text();
                case 't': Wort("true"); return true;
                case 'f': Wort("false"); return false;
                case 'n': Wort("null"); return null;
                default: return Zahl();
            }
        }

        string Text()
        {
            int a = ++i;                                                            // hinter dem Anfuehrungszeichen
            while (i < s.Length && s[i] != '"' && s[i] != '\\') i++;
            if (i < s.Length && s[i] == '"') return s.Substring(a, i++ - a);         // der haeufige Fall: nichts zu ersetzen
            var b = new StringBuilder(s, a, i - a, Math.Max(16, (i - a) * 2));
            for (;;)
            {
                char c = Jetzt(); i++;
                if (c == '"') return b.ToString();
                if (c != '\\') { b.Append(c); continue; }
                c = Jetzt(); i++;
                switch (c)
                {
                    case 'n': b.Append('\n'); break;
                    case 'r': b.Append('\r'); break;
                    case 't': b.Append('\t'); break;
                    case 'b': b.Append('\b'); break;
                    case 'f': b.Append('\f'); break;
                    case 'u':
                        if (i + 4 > s.Length) throw Falsch("\\u unvollstaendig");
                        b.Append((char)ushort.Parse(s.Substring(i, 4), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture)); i += 4; break;
                    default: b.Append(c); break;                                   // \" \\ \/
                }
            }
        }

        object Zahl()
        {
            int a = i;
            while (i < s.Length && (s[i] >= '0' && s[i] <= '9' || s[i] == '-' || s[i] == '+' || s[i] == '.' || s[i] == 'e' || s[i] == 'E')) i++;
            double v;
            if (i == a || !double.TryParse(s.Substring(a, i - a), NumberStyles.Float, CultureInfo.InvariantCulture, out v)) { i = a; throw Falsch("Wert erwartet"); }
            return v;
        }
    }
}
