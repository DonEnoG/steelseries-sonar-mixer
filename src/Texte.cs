// Mixer for SteelSeries Sonar: alle Texte an einer Stelle, in jeder Sprache.
// Die Sprache kommt von Windows. In den Einstellungen laesst sie sich aendern, "--lang de" beim Start legt sie fuer diesen einen Start fest.
using System;
using System.ComponentModel;
using System.Globalization;

namespace SonarMixer
{
    public static class Texte
    {
        // Eine neue Sprache: hier Kuerzel und Name eintragen und unten jedem Text eine Fassung anhaengen, immer in derselben Reihenfolge. Fehlt eine, steht dort Englisch.
        public static readonly string[] Codes = { "en", "de", "es", "fr", "pt" }, Namen = { "English", "Deutsch", "Español", "Français", "Português" };
        public static int Nr { get; private set; }                 // die Sprache, die gerade zu sehen ist
        public static int Gewaehlt { get; private set; }           // -1: automatisch, also die Sprache von Windows

        static Texte()
        {
            var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "--lang"); Gewaehlt = i >= 0 && i + 1 < a.Length ? Finden(a[i + 1]) : -1;
            if (Gewaehlt < 0) Gewaehlt = Finden(Merkzettel.Holen("language"));
            Nr = Gewaehlt < 0 ? VonWindows : Gewaehlt;
        }
        static int Finden(string s) { return Array.FindIndex(Codes, c => s.Trim().StartsWith(c, StringComparison.OrdinalIgnoreCase)); }
        public static int VonWindows { get { return Math.Max(0, Finden(CultureInfo.CurrentUICulture.Name)); } }

        // Der Name des Ereignisses ist vorgegeben: daran merkt das Fenster, dass es seine Texte neu holen muss.
        public static event EventHandler<PropertyChangedEventArgs> StaticPropertyChanged;
        public static void Waehlen(int nr)
        {
            Gewaehlt = nr; Nr = nr < 0 ? VonWindows : nr; Merkzettel.Setzen("language", nr < 0 ? "auto" : Codes[nr]);
            if (StaticPropertyChanged != null) StaticPropertyChanged(null, new PropertyChangedEventArgs(""));
        }

        public static string T(params string[] s) { return s[Nr < s.Length ? Nr : 0]; }

        public static string Name { get { return T("Mixer for SteelSeries Sonar", "Mixer für SteelSeries Sonar", "Mezclador para SteelSeries Sonar", "Mixeur pour SteelSeries Sonar", "Mixer para SteelSeries Sonar"); } }

        // ---- Fenster
        public static string Oeffnen { get { return T("Open SteelSeries GG", "SteelSeries öffnen", "Abrir SteelSeries GG", "Ouvrir SteelSeries GG", "Abrir SteelSeries GG"); } }
        public static string Master { get { return "MASTER"; } }
        public static string Mikro { get { return T("MIC", "MIKRO", "MICRO", "MICRO", "MIC"); } }
        public static string Voreinstellungen { get { return T("PRESETS", "VOREINSTELLUNGEN", "PREAJUSTES", "PRÉRÉGLAGES", "PREDEFINIÇÕES"); } }
        public static string AlleAusgaenge { get { return T("ALL OUTPUT DEVICES", "ALLE AUSGABEGERÄTE", "DISPOSITIVOS DE SALIDA", "PÉRIPHÉRIQUES DE SORTIE", "DISPOSITIVOS DE SAÍDA"); } }
        public static string MikroEingabe { get { return T("MIC INPUT", "MIKRO EINGABE", "ENTRADA DE MICRÓFONO", "ENTRÉE MICRO", "ENTRADA DE MICROFONE"); } }
        public static string Geraetemanager { get { return T("Device manager", "Gerätemanager", "Gestor de dispositivos", "Gérer les périphériques", "Gerenciar dispositivos"); } }
        public static string Favoriten { get { return T("Favorites", "Favoriten", "Favoritos", "Favoris", "Favoritos"); } }
        public static string Durchsuchen { get { return T("Browse", "Durchsuchen", "Explorar", "Parcourir", "Explorar"); } }
        public static string KeineFavoriten { get { return T("No favorites", "Keine Favoriten", "Sin favoritos", "Aucun favori", "Sem favoritos"); } }
        public static string KeineVoreinstellung { get { return T("No preset", "Keine Voreinstellung", "Sin preajuste", "Aucun préréglage", "Sem predefinição"); } }
        public static string Verschiedene { get { return T("Different devices", "Verschiedene Geräte", "Dispositivos distintos", "Périphériques différents", "Dispositivos diferentes"); } }
        public static string KeinGeraet { get { return T("No device selected", "Kein Gerät ausgewählt", "Ningún dispositivo", "Aucun périphérique", "Nenhum dispositivo"); } }
        public static string GeraetWaehlen { get { return T("Choose a device …", "Ein Gerät wählen …", "Elige un dispositivo…", "Choisir un périphérique…", "Escolha um dispositivo…"); } }
        public static string NichtVerbunden { get { return T("{0} is not connected.", "{0} ist nicht verbunden.", "{0} no está conectado.", "{0} n'est pas connecté.", "{0} não está conectado."); } }

        public static string LauterTipp { get { return T("Louder, up to 200%. For this device only.", "Lauter, bis 200 %. Gilt nur für dieses Gerät.", "Más alto, hasta el 200 %. Solo para este dispositivo.", "Plus fort, jusqu'à 200 %. Seulement pour cet appareil.", "Mais alto, até 200%. Só para este dispositivo."); } }
        public static string Ausblenden { get { return T("Hide", "Ausblenden", "Ocultar", "Masquer", "Ocultar"); } }
        public static string RechtsAusblenden { get { return T("Right-click to hide", "Rechtsklick: ausblenden", "Clic derecho para ocultar", "Clic droit pour masquer", "Clique direito para ocultar"); } }
        public static string WiederZeigen { get { return T("Show hidden devices ({0})", "Ausgeblendete wieder zeigen ({0})", "Mostrar los ocultos ({0})", "Afficher les appareils masqués ({0})", "Mostrar os ocultos ({0})"); } }

        // ---- Einstellungen
        public static string Einstellungen { get { return T("Settings", "Einstellungen", "Ajustes", "Réglages", "Configurações"); } }
        public static string EinstellungenKopf { get { return Einstellungen.ToUpper(CultureInfo.InvariantCulture); } }
        public static string Sprache { get { return T("Language", "Sprache", "Idioma", "Langue", "Idioma"); } }
        public static string Automatisch { get { return T("Automatic", "Automatisch", "Automático", "Automatique", "Automático"); } }
        public static string Aussehen { get { return T("Theme", "Design", "Tema", "Thème", "Tema"); } }
        public static string Dunkel { get { return T("Dark", "Dunkel", "Oscuro", "Sombre", "Escuro"); } }
        public static string Hell { get { return T("Light", "Hell", "Claro", "Clair", "Claro"); } }
        public static string Tastenkuerzel { get { return T("Keyboard shortcuts", "Tastenkürzel", "Atajos de teclado", "Raccourcis clavier", "Atalhos de teclado"); } }
        public static string KuerzelKopf { get { return Tastenkuerzel.ToUpper(CultureInfo.InvariantCulture); } }
        public static string KuerzelOeffnen { get { return T("Open and close", "Öffnen und schließen", "Abrir y cerrar", "Ouvrir et fermer", "Abrir e fechar"); } }
        public static string KuerzelHilfe { get { return T("Opens and closes the mixer from anywhere, even in a game.", "Öffnet und schließt den Mixer von überall, auch im Spiel.", "Abre y cierra el mezclador desde cualquier lugar, también en un juego.", "Ouvre et ferme le mixeur depuis n'importe où, même en jeu.", "Abre e fecha o mixer de qualquer lugar, até durante um jogo."); } }
        public static string KuerzelWechseln { get { return T("Switch output", "Ausgang wechseln", "Cambiar salida", "Changer de sortie", "Trocar saída"); } }
        public static string WechselHilfe { get { return T("Jumps back and forth between the last two devices you used, for example headphones and speakers.", "Springt zwischen den letzten zwei Geräten hin und her, die du benutzt hast, zum Beispiel Kopfhörer und Boxen.", "Alterna entre los dos últimos dispositivos que usaste, por ejemplo auriculares y altavoces.", "Alterne entre les deux derniers appareils utilisés, par exemple le casque et les enceintes.", "Alterna entre os dois últimos dispositivos que você usou, por exemplo fone e caixas de som."); } }
        public static string KeinZweites { get { return T("No second device connected", "Kein zweites Gerät verbunden", "No hay un segundo dispositivo", "Aucun deuxième appareil connecté", "Nenhum segundo dispositivo"); } }
        public static string Keins { get { return T("None", "Keins", "Ninguno", "Aucun", "Nenhum"); } }
        public static string TastenDruecken { get { return T("Press keys …", "Tasten drücken …", "Pulsa las teclas…", "Appuyez sur les touches…", "Pressione as teclas…"); } }
        public static string SchonBelegt { get { return T("Already in use", "Schon belegt", "Ya está en uso", "Déjà utilisé", "Já está em uso"); } }
        public static string Entfernen { get { return T("Remove", "Entfernen", "Quitar", "Supprimer", "Remover"); } }
        public static string Strg { get { return T("Ctrl", "Strg"); } }
        public static string Umschalt { get { return T("Shift", "Umschalt", "Mayús", "Maj", "Shift"); } }
        public static string Leertaste { get { return T("Space", "Leertaste", "Espacio", "Espace", "Espaço"); } }
        public static string Autostart { get { return T("Start with Windows", "Mit Windows starten", "Iniciar con Windows", "Démarrer avec Windows", "Iniciar com o Windows"); } }
        public static string IntroZeigen { get { return T("Show the intro again", "Intro noch mal zeigen", "Ver la intro otra vez", "Revoir l'intro", "Ver a intro de novo"); } }
        public static string Zurueck { get { return T("Back", "Zurück", "Atrás", "Retour", "Voltar"); } }

        // ---- Idee oder Problem: die Seite, ueber die man dem Entwickler schreibt
        public static string RueckZeile { get { return T("Idea or problem? Write to me", "Idee oder Problem? Schreib mir", "¿Idea o problema? Escríbeme", "Une idée, un souci ? Écrivez-moi", "Ideia ou problema? Escreva para mim"); } }
        public static string RueckKopf { get { return T("Idea or problem", "Idee oder Problem", "Idea o problema", "Idée ou souci", "Ideia ou problema").ToUpper(CultureInfo.InvariantCulture); } }
        public static string RueckEinladung { get { return T("Missing something in the mixer? Wishing for a small tool for another app? Or is something not working? Write to me. I read everything myself.", "Fehlt dir etwas im Mixer? Wünschst du dir ein kleines Tool für eine andere App? Oder klappt etwas nicht? Schreib mir. Ich lese alles selbst.", "¿Echas algo en falta en el mezclador? ¿Te gustaría una pequeña herramienta para otra app? ¿O algo no funciona? Escríbeme. Lo leo todo yo mismo.", "Il vous manque quelque chose dans le mixeur ? Vous aimeriez un petit outil pour une autre appli ? Ou quelque chose ne marche pas ? Écrivez-moi. Je lis tout moi-même.", "Falta alguma coisa no mixer? Gostaria de uma pequena ferramenta para outro app? Ou algo não funciona? Escreva para mim. Eu mesmo leio tudo."); } }
        public static string RueckPlatz { get { return T("Your idea, wish or problem", "Deine Idee, dein Wunsch oder dein Problem", "Tu idea, deseo o problema", "Votre idée, souhait ou problème", "Sua ideia, desejo ou problema"); } }
        public static string RueckKontakt { get { return T("For a reply: Discord or email (optional)", "Für eine Antwort: Discord oder E-Mail (freiwillig)", "Para responderte: Discord o correo (opcional)", "Pour une réponse : Discord ou e-mail (facultatif)", "Para resposta: Discord ou e-mail (opcional)"); } }
        public static string RueckHinweis { get { return T("Only what you write here is sent, plus the mixer's version and language.", "Gesendet wird nur, was du hier schreibst, dazu Version und Sprache des Mixers.", "Solo se envía lo que escribes aquí, más la versión y el idioma del mezclador.", "Seul ce que vous écrivez ici est envoyé, avec la version et la langue du mixeur.", "Só é enviado o que você escreve aqui, mais a versão e o idioma do mixer."); } }
        public static string Senden { get { return T("Send", "Senden", "Enviar", "Envoyer", "Enviar"); } }
        public static string RueckSendet { get { return T("Sending …", "Wird gesendet …", "Enviando…", "Envoi en cours…", "Enviando…"); } }
        public static string RueckDanke { get { return T("Thank you! Your message has arrived.", "Danke! Deine Nachricht ist angekommen.", "¡Gracias! Tu mensaje ha llegado.", "Merci ! Votre message est bien arrivé.", "Obrigado! Sua mensagem chegou."); } }
        public static string RueckDankeTitel { get { var s = RueckDanke; return s.Substring(0, s.IndexOf('!') + 1); } }       // "Danke!" gross, der Rest darunter
        public static string RueckDankeText { get { var s = RueckDanke; return s.Substring(s.IndexOf('!') + 1).Trim(); } }
        public static string RueckFehler { get { return T("That didn't work. Please check your internet connection and try again.", "Das hat nicht geklappt. Bitte prüf deine Internetverbindung und versuch es noch einmal.", "No ha funcionado. Comprueba tu conexión a internet e inténtalo de nuevo.", "Cela n'a pas fonctionné. Vérifiez votre connexion internet et réessayez.", "Não funcionou. Verifique sua conexão com a internet e tente de novo."); } }
        public static string RueckWarten { get { return T("Please wait a moment before sending another message.", "Bitte warte einen Moment, bevor du noch eine Nachricht schickst.", "Espera un momento antes de enviar otro mensaje.", "Patientez un instant avant d'envoyer un autre message.", "Aguarde um momento antes de enviar outra mensagem."); } }
        public static string RueckOhne { get { return T("Sending is not set up in this build yet.", "Das Senden ist in dieser Fassung noch nicht eingerichtet.", "El envío aún no está configurado en esta versión.", "L'envoi n'est pas encore configuré dans cette version.", "O envio ainda não está configurado nesta versão."); } }
        public static string RueckBeispiel { get { return T("A hotkey that switches between headphones and speakers would be great!", "Eine Taste, die zwischen Kopfhörer und Boxen wechselt, wäre super!", "¡Un atajo para cambiar entre auriculares y altavoces estaría genial!", "Un raccourci pour passer du casque aux enceintes, ce serait top !", "Um atalho para trocar entre fone e caixas de som seria ótimo!"); } }       // nur fuer die Bilder der Beschreibung

        // ---- Hinweis, wenn SteelSeries nicht bereit ist
        public static string AusTitel { get { return T("SteelSeries GG is not running", "SteelSeries läuft nicht", "SteelSeries GG no está abierto", "SteelSeries GG n'est pas lancé", "O SteelSeries GG não está aberto"); } }
        public static string AusText { get { return T("The mixer needs SteelSeries GG\nto switch your audio.", "Ohne SteelSeries lässt sich\nder Ton nicht umstellen.", "Sin SteelSeries GG\nno se puede cambiar el audio.", "Sans SteelSeries GG,\nimpossible de changer le son.", "Sem o SteelSeries GG\nnão dá para trocar o áudio."); } }
        public static string StartetTitel { get { return T("SteelSeries GG is starting", "SteelSeries startet gerade", "SteelSeries GG se está iniciando", "SteelSeries GG démarre", "O SteelSeries GG está iniciando"); } }
        public static string StartetText { get { return T("This takes a few seconds.\nThe window connects on its own.", "Das dauert ein paar Sekunden.\nDas Fenster verbindet sich von selbst.", "Tarda unos segundos.\nLa ventana se conecta sola.", "Cela prend quelques secondes.\nLa fenêtre se connecte toute seule.", "Leva alguns segundos.\nA janela se conecta sozinha."); } }
        public static string SonarAusTitel { get { return T("Sonar is turned off", "Sonar ist ausgeschaltet", "Sonar está desactivado", "Sonar est désactivé", "O Sonar está desativado"); } }
        public static string SonarAusText { get { return T("Turn on Sonar in SteelSeries GG,\nthen this window picks up.", "Schalte in SteelSeries Sonar ein,\ndann geht es hier weiter.", "Activa Sonar en SteelSeries GG\ny esta ventana seguirá sola.", "Activez Sonar dans SteelSeries GG\net cette fenêtre prend le relais.", "Ative o Sonar no SteelSeries GG\ne esta janela continua sozinha."); } }
        public static string StreamerTitel { get { return T("Sonar is in Streamer mode", "Sonar steht auf Streamer-Modus", "Sonar está en modo Streamer", "Sonar est en mode Streamer", "O Sonar está no modo Streamer"); } }
        public static string StreamerText { get { return T("This window needs Classic mode.\nYou can switch to it in SteelSeries GG.", "Dieses Fenster braucht den Modus Classic.\nDu kannst ihn in SteelSeries einstellen.", "Esta ventana necesita el modo Classic.\nPuedes activarlo en SteelSeries GG.", "Cette fenêtre a besoin du mode Classic.\nActivez-le dans SteelSeries GG.", "Esta janela precisa do modo Classic.\nVocê pode ativá-lo no SteelSeries GG."); } }
        public static string FehlerTitel { get { return T("SteelSeries GG is not responding", "SteelSeries antwortet nicht", "SteelSeries GG no responde", "SteelSeries GG ne répond pas", "O SteelSeries GG não responde"); } }
        public static string FehlerText { get { return T("Restart SteelSeries GG.\nThe window reconnects afterwards.", "Starte SteelSeries neu.\nDas Fenster verbindet sich dann von selbst.", "Reinicia SteelSeries GG.\nDespués la ventana se conecta sola.", "Redémarrez SteelSeries GG.\nLa fenêtre se reconnecte toute seule.", "Reinicie o SteelSeries GG.\nDepois a janela se conecta sozinha."); } }

        // ---- Meldungen, wenn etwas nicht geklappt hat
        public static string LautFehler { get { return T("The volume could not be changed.", "Die Lautstärke ließ sich nicht ändern.", "No se pudo cambiar el volumen.", "Le volume n'a pas pu être modifié.", "Não foi possível mudar o volume."); } }
        public static string NichtErreichbar { get { return T("{0} cannot be reached.", "{0} ist nicht erreichbar.", "No se puede acceder a {0}.", "{0} est inaccessible.", "Não foi possível acessar {0}."); } }
        public static string ProfilFehler { get { return T("The preset could not be changed.", "Die Voreinstellung ließ sich nicht umstellen.", "No se pudo cambiar el preajuste.", "Le préréglage n'a pas pu être changé.", "Não foi possível mudar a predefinição."); } }
        public static string MikroFehler { get { return T("The microphone could not be muted or unmuted.", "Das Mikrofon ließ sich nicht umschalten.", "No se pudo silenciar o activar el micrófono.", "Le micro n'a pas pu être coupé ou réactivé.", "Não foi possível silenciar ou ativar o microfone."); } }
        public static string TonFehler { get { return T("The sound could not be muted or unmuted.", "Der Ton ließ sich nicht umschalten.", "No se pudo silenciar o activar el sonido.", "Le son n'a pas pu être coupé ou réactivé.", "Não foi possível silenciar ou ativar o som."); } }
        public static string StartFehler { get { return T("SteelSeries GG could not be started.", "SteelSeries ließ sich nicht starten.", "No se pudo abrir SteelSeries GG.", "Impossible de lancer SteelSeries GG.", "Não foi possível abrir o SteelSeries GG."); } }

        // ---- Menue und Text am Symbol neben der Uhr
        public static string Beenden { get { return T("Quit mixer", "Mixer beenden", "Salir del mezclador", "Quitter le mixeur", "Encerrar o mixer"); } }
        public static string TippAusgang { get { return T("Output: ", "Ausgang: ", "Salida: ", "Sortie : ", "Saída: "); } }
        public static string TippEingang { get { return T("Input: ", "Eingang: ", "Entrada: ", "Entrée : ", "Entrada: "); } }
        public static string TippVerschieden { get { return T("different devices", "verschieden", "varios", "plusieurs", "vários"); } }
        public static string TippKeiner { get { return T("none", "keiner", "ninguna", "aucune", "nenhuma"); } }
        public static string TippStumm { get { return T(" (muted)", " (stumm)", " (silenciado)", " (coupé)", " (mudo)"); } }

        // ---- Startbildschirm, kommt nur beim allerersten Start
        public static string Start1 { get { return T("Quickly switch headphones, speakers and mic\nwithout opening SteelSeries GG.", "Kopfhörer, Boxen und Mikro schnell wechseln,\nohne SteelSeries GG zu öffnen.", "Cambia de auriculares, altavoces y micrófono\nsin abrir SteelSeries GG.", "Changez de casque, d'enceintes et de micro\nsans ouvrir SteelSeries GG.", "Troque de fone, caixas de som e microfone\nsem abrir o SteelSeries GG."); } }
        public static string Unabhaengig { get { return T("An independent project, not made by SteelSeries.", "Unabhängiges Projekt, nicht von SteelSeries.", "Proyecto independiente, no es de SteelSeries.", "Projet indépendant, sans lien avec SteelSeries.", "Projeto independente, não é da SteelSeries."); } }
        public static string Start2Titel { get { return T("It lives next to the clock", "Er sitzt unten neben der Uhr", "Está junto al reloj", "Il est à côté de l'horloge", "Ele fica ao lado do relógio"); } }
        public static string Start2 { get { return T("One click opens it, another click closes it.\nNo icon? It hides behind the small arrow.\nRight-click for the settings.", "Ein Klick öffnet ihn, noch ein Klick schließt ihn.\nKein Symbol da? Es steckt hinter dem kleinen Pfeil.\nRechtsklick: Einstellungen.", "Un clic lo abre, otro clic lo cierra.\n¿No ves el icono? Está detrás de la flechita.\nClic derecho: ajustes.", "Un clic l'ouvre, un autre le ferme.\nPas d'icône ? Elle est derrière la petite flèche.\nClic droit : réglages.", "Um clique abre, outro clique fecha.\nNão vê o ícone? Ele está atrás da setinha.\nClique direito: configurações."); } }
        public static string Start3Titel { get { return T("Sound on the left, mic on the right", "Links hörst du, rechts sprichst du", "Izquierda: sonido, derecha: micro", "Le son à gauche, le micro à droite", "Som à esquerda, microfone à direita"); } }
        public static string Start3 { get { return T("Pick a device: game, chat and media all switch.\nThe faders change the volume.", "Wähle ein Gerät: Spiel, Chat und Musik wechseln mit.\nMit den Reglern machst du lauter und leiser.", "Elige un dispositivo: juego, chat y música cambian.\nCon los controles subes y bajas el volumen.", "Choisissez un appareil : jeu, chat et musique suivent.\nLes curseurs règlent le volume.", "Escolha um dispositivo: jogo, chat e música mudam.\nOs controles ajustam o volume."); } }
        public static string Start4Titel { get { return T("Thanks for using it!", "Vielen Dank fürs Nutzen!", "¡Gracias por usarlo!", "Merci de l'utiliser !", "Obrigado por usar!"); } }
        public static string Start4 { get { return T("I had to open SteelSeries every single time, and it really annoyed me. So I built my own little mixer, and now I'm sharing it with you.", "Ich musste jedes Mal SteelSeries öffnen, und das hat mich echt genervt. Also habe ich mir das selbst gebaut und teile es jetzt mit euch.", "Tenía que abrir SteelSeries cada vez y me molestaba mucho. Así que hice mi propio mezclador y ahora lo comparto contigo.", "Je devais ouvrir SteelSeries à chaque fois, et ça m'énervait vraiment. J'ai donc créé mon propre mixeur, et je le partage avec vous.", "Eu tinha que abrir o SteelSeries toda vez, e isso me irritava muito. Então fiz meu próprio mixer e agora divido com vocês."); } }
        public static string IchBin { get { return T("I'm Nurettin", "Ich bin Nurettin", "Soy Nurettin", "Je suis Nurettin", "Sou o Nurettin"); } }
        public static string Gruender { get { return T("Developer of this tool\nand founder of Scalpello,\nan IT and design agency", "Entwickler dieses Tools\nund Gründer von Scalpello,\neiner IT- und Designagentur", "Creador de esta herramienta\ny fundador de Scalpello,\nagencia de TI y diseño", "Développeur de cet outil\net fondateur de Scalpello,\nagence informatique et design", "Criador desta ferramenta\ne fundador da Scalpello,\nagência de TI e design"); } }
        public static string GruenderKurz { get { var z = Gruender.Split('\n'); return z[0] + "\n" + z[1].TrimEnd(','); } }       // die ersten beiden Zeilen, fuer die Einstellungen
        public static string EntwicklerKarte { get { return IchBin + ". " + GruenderKurz.Replace("\n", " ") + ". " + Anfragen; } }       // fuer Vorleseprogramme
        public static string DankKarte { get { return IchBin + ". " + Gruender.Replace("\n", " ") + ". " + Anfragen; } }       // fuer Vorleseprogramme
        public static string Anfragen { get { return T("Start a project", "Projekt anfragen", "Iniciar un proyecto", "Lancer un projet", "Iniciar um projeto"); } }
        public static string Weiter { get { return T("Next", "Weiter", "Siguiente", "Suivant", "Avançar"); } }
        public static string Schliessen { get { return T("Close", "Schließen", "Cerrar", "Fermer", "Fechar"); } }
        public static string MixerOeffnen { get { return T("Open the mixer", "Mixer öffnen", "Abrir el mezclador", "Ouvrir le mixeur", "Abrir o mixer"); } }
        public static string Kopfhoerer { get { return T("Headphones", "Kopfhörer", "Auriculares", "Casque", "Fone"); } }
        public static string Lautsprecher { get { return T("Speakers", "Lautsprecher", "Altavoces", "Enceintes", "Caixas de som"); } }

        // ---- Namen fuer Vorleseprogramme
        public static string LautMaster { get { return T("Master volume", "Lautstärke Master", "Volumen master", "Volume master", "Volume master"); } }
        public static string LautMikro { get { return T("Mic volume", "Lautstärke Mikro", "Volumen del micrófono", "Volume du micro", "Volume do microfone"); } }
        public static string ZahlGeraet { get { return T("Device volume", "Lautstärke des Geräts", "Volumen del dispositivo", "Volume du périphérique", "Volume do dispositivo"); } }
        public static string ZahlMikro { get { return T("Mic volume in Windows", "Mikro-Lautstärke in Windows", "Volumen del micrófono en Windows", "Volume du micro dans Windows", "Volume do microfone no Windows"); } }
        public static string Lauter { get { return T("Louder", "Lauter", "Más alto", "Plus fort", "Mais alto"); } }
        public static string Leiser { get { return T("Quieter", "Leiser", "Más bajo", "Moins fort", "Mais baixo"); } }
        public static string VoreinstellungMikro { get { return T("Mic preset", "Voreinstellung Mikro", "Preajuste del micrófono", "Préréglage du micro", "Predefinição do microfone"); } }
        public static string ArtAusgang { get { return T("Output", "Ausgang", "Salida", "Sortie", "Saída"); } }
        public static string ArtMikrofon { get { return T("Microphone", "Mikrofon", "Micrófono", "Microphone", "Microfone"); } }
        public static string MasterStumm { get { return T("Mute master", "Master stumm schalten", "Silenciar master", "Couper le master", "Silenciar master"); } }
        public static string MasterAn { get { return T("Unmute master", "Master einschalten", "Activar master", "Réactiver le master", "Ativar master"); } }
        public static string MikroStumm { get { return T("Mute mic", "Mikro stumm schalten", "Silenciar micrófono", "Couper le micro", "Silenciar microfone"); } }
        public static string MikroAn { get { return T("Unmute mic", "Mikro einschalten", "Activar micrófono", "Réactiver le micro", "Ativar microfone"); } }
    }
}
