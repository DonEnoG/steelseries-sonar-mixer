// Tonpult: alle Texte, die man im Fenster, im Menue und am Symbol liest, an einer Stelle.
// Auf einem deutschen Windows deutsch, sonst englisch. "--lang de" oder "--lang en" beim Start legt die Sprache fest.
using System;
using System.Globalization;

namespace Tonpult
{
    public static class Texte
    {
        public static readonly bool Deutsch = Waehlen();

        static bool Waehlen()
        {
            var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "--lang");
            string s = i >= 0 && i + 1 < a.Length ? a[i + 1] : CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
            return s.StartsWith("de", StringComparison.OrdinalIgnoreCase);
        }

        public static string T(string de, string en) { return Deutsch ? de : en; }

        // ---- Fenster
        public static readonly string Oeffnen = T("SteelSeries öffnen", "Open SteelSeries GG");
        public static readonly string Master = "MASTER";
        public static readonly string Mikro = T("MIKRO", "MIC");
        public static readonly string Voreinstellungen = T("VOREINSTELLUNGEN", "PRESETS");
        public static readonly string AlleAusgaenge = T("ALLE AUSGABEGERÄTE", "ALL OUTPUT DEVICES");
        public static readonly string MikroEingabe = T("MIKRO EINGABE", "MIC INPUT");
        public static readonly string Geraetemanager = T("Gerätemanager", "Device manager");
        public static readonly string Favoriten = T("Favoriten", "Favorites");
        public static readonly string Durchsuchen = T("Durchsuchen", "Browse");
        public static readonly string KeineFavoriten = T("Keine Favoriten", "No favorites");
        public static readonly string KeineVoreinstellung = T("Keine Voreinstellung", "No preset");
        public static readonly string Verschiedene = T("Verschiedene Geräte", "Different devices");
        public static readonly string KeinGeraet = T("Kein Gerät ausgewählt", "No device selected");
        public static readonly string GeraetWaehlen = T("Ein Gerät wählen …", "Choose a device …");
        public static readonly string NichtVerbunden = T("{0} ist nicht verbunden.", "{0} is not connected.");

        // ---- Hinweis, wenn SteelSeries nicht bereit ist
        public static readonly string AusTitel = T("SteelSeries läuft nicht", "SteelSeries GG is not running");
        public static readonly string AusText = T("Ohne SteelSeries lässt sich der Ton nicht umstellen.", "Tonpult needs SteelSeries GG to switch your audio.");
        public static readonly string StartetTitel = T("SteelSeries startet gerade", "SteelSeries GG is starting");
        public static readonly string StartetText = T("Das dauert ein paar Sekunden. Das Fenster verbindet sich von selbst.", "This takes a few seconds. The window connects on its own.");
        public static readonly string SonarAusTitel = T("Sonar ist ausgeschaltet", "Sonar is turned off");
        public static readonly string SonarAusText = T("Schalte in SteelSeries den Bereich Sonar ein, dann geht es hier weiter.", "Turn on Sonar in SteelSeries GG, then this window picks up.");
        public static readonly string StreamerTitel = T("Sonar steht auf Streamer-Modus", "Sonar is in Streamer mode");
        public static readonly string StreamerText = T("Dieses Fenster arbeitet mit dem normalen Modus. Stell den Mixer in SteelSeries auf Classic.", "This window works with Classic mode. Switch the mixer in SteelSeries GG to Classic.");
        public static readonly string FehlerTitel = T("SteelSeries antwortet nicht richtig", "SteelSeries GG is not responding properly");
        public static readonly string FehlerText = T("Starte SteelSeries neu. Das Fenster verbindet sich danach von selbst.", "Restart SteelSeries GG. The window reconnects afterwards.");

        // ---- Meldungen, wenn etwas nicht geklappt hat
        public static readonly string LautFehler = T("Die Lautstärke ließ sich nicht ändern.", "The volume could not be changed.");
        public static readonly string NichtErreichbar = T("{0} ist nicht erreichbar.", "{0} cannot be reached.");
        public static readonly string ProfilFehler = T("Die Voreinstellung ließ sich nicht umstellen.", "The preset could not be changed.");
        public static readonly string MikroFehler = T("Das Mikrofon ließ sich nicht umschalten.", "The microphone could not be muted or unmuted.");
        public static readonly string TonFehler = T("Der Ton ließ sich nicht umschalten.", "The sound could not be muted or unmuted.");
        public static readonly string StartFehler = T("SteelSeries ließ sich nicht starten.", "SteelSeries GG could not be started.");

        // ---- Menue und Text am Symbol neben der Uhr
        public static readonly string Autostart = T("Mit Windows starten", "Start with Windows");
        public static readonly string Beenden = T("Tonpult beenden", "Quit Tonpult");
        public static readonly string TippAusgang = T("Ausgang: ", "Output: ");
        public static readonly string TippEingang = T("Eingang: ", "Input: ");
        public static readonly string TippVerschieden = T("verschieden", "different devices");
        public static readonly string TippKeiner = T("keiner", "none");
        public static readonly string TippStumm = T(" (stumm)", " (muted)");

        // ---- Namen fuer Vorleseprogramme
        public static readonly string LautMaster = T("Lautstärke Master", "Master volume");
        public static readonly string LautMikro = T("Lautstärke Mikro", "Mic volume");
        public static readonly string ZahlGeraet = T("Geräte-Lautstärke in Windows", "Device volume in Windows");
        public static readonly string ZahlMikro = T("Mikro-Lautstärke in Windows", "Mic volume in Windows");
        public static readonly string VoreinstellungMikro = T("Voreinstellung Mikro", "Mic preset");
        public static readonly string ArtAusgang = T("Ausgang", "Output");
        public static readonly string ArtMikrofon = T("Mikrofon", "Microphone");
        public static readonly string MasterStumm = T("Master stumm schalten", "Mute master");
        public static readonly string MasterAn = T("Master einschalten", "Unmute master");
        public static readonly string MikroStumm = T("Mikro stumm schalten", "Mute mic");
        public static readonly string MikroAn = T("Mikro einschalten", "Unmute mic");
    }
}
