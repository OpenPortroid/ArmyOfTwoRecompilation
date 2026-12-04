using System;
using System.Collections.Generic;
using System.Globalization;

namespace AO2Launcher
{
    // The launcher's text in the language chosen for the game (the "language"
    // setting; auto: Windows' language when the game has it, else English, as
    // the game decides). Every string is keyed by its English: L.T("Settings")
    // is that row's text in the current language, the English itself when the
    // table has none. The text is translated where it is drawn, so a change
    // of the language shows at once.
    static partial class L
    {
        // en, then ru, fr, de, es, it (Table's columns), pt (TextPt.cs).
        static readonly string[] Codes = { "ru", "fr", "de", "es", "it", "pt" };
        const int Pt = 5;
        static int lang = -1; // index into Codes; -1: English

        public static string Code
        {
            get { return lang < 0 ? "en" : Codes[lang]; }
        }

        public static void Set(string setting)
        {
            string code = setting;
            if (Array.IndexOf(Codes, code) < 0 && code != "en")
            {
                code = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
            }
            lang = Array.IndexOf(Codes, code);
        }

        public static string T(string en)
        {
            if (en == null || lang < 0)
            {
                return en;
            }
            if (lang == Pt)
            {
                string pt;
                return PtTable.TryGetValue(en, out pt) ? pt : en;
            }
            string[] row;
            if (!Table.TryGetValue(en, out row))
            {
                return en;
            }
            return row[lang];
        }

        // `en` and every translation of it (to lay out text the same in every language).
        public static IEnumerable<string> All(string en)
        {
            yield return en;
            string[] row;
            if (en != null && Table.TryGetValue(en, out row))
            {
                foreach (string s in row)
                {
                    yield return s;
                }
            }
            string pt;
            if (en != null && PtTable.TryGetValue(en, out pt))
            {
                yield return pt;
            }
        }

        public static string F(string en, params object[] args)
        {
            return string.Format(T(en), args);
        }

        static readonly Dictionary<string, string[]> Table = Build();
        static readonly Dictionary<string, string> PtTable = BuildPt();

        static Dictionary<string, string[]> Build()
        {
            var t = new Dictionary<string, string[]>();
            Action<string, string, string, string, string, string> a = (en, ru, fr, de, es, it) =>
                t[en] = new[] { ru, fr, de, es, it };

            // --- Achievements tab ---
            a("ACHIEVEMENTS", "ДОСТИЖЕНИЯ", "SUCCÈS", "ERFOLGE", "LOGROS", "OBIETTIVI");
            a("Main game", "Основная игра", "Jeu principal", "Hauptspiel", "Juego principal", "Gioco principale");
            a("SSC Challenge Pack", "SSC Challenge Pack", "SSC Challenge Pack", "SSC Challenge Pack", "SSC Challenge Pack", "SSC Challenge Pack");
            a("Veteran Map Pack", "Veteran Map Pack", "Veteran Map Pack", "Veteran Map Pack", "Veteran Map Pack", "Veteran Map Pack");
            a("Profile {0}: {1} of {2} unlocked, {3} of {4} G", "Профиль {0}: получено {1} из {2}, {3} из {4} G",
              "Profil {0} : {1} sur {2} débloqués, {3} sur {4} G", "Profil {0}: {1} von {2} freigeschaltet, {3} von {4} G",
              "Perfil {0}: {1} de {2} desbloqueados, {3} de {4} G", "Profilo {0}: {1} di {2} sbloccati, {3} di {4} G");
            a("Unlock notices", "Уведомления о достижениях", "Notifications de succès", "Erfolgsbenachrichtigungen", "Avisos de logros", "Notifiche degli obiettivi");
            a("Show an in-game notice with a sound when an achievement unlocks. When off, achievements still unlock, just silently.",
              "Показывать в игре уведомление со звуком при получении достижения. Если выключено, достижения всё равно открываются, но без уведомления.",
              "Afficher une notification sonore dans le jeu quand un succès est débloqué. Désactivé : les succès se débloquent quand même, en silence.",
              "Im Spiel eine Meldung mit Ton zeigen, wenn ein Erfolg freigeschaltet wird. Aus: Erfolge werden trotzdem freigeschaltet, nur still.",
              "Mostrar un aviso con sonido en el juego al desbloquear un logro. Desactivado: los logros se desbloquean igual, en silencio.",
              "Mostra nel gioco una notifica con suono quando si sblocca un obiettivo. Disattivato: gli obiettivi si sbloccano comunque, in silenzio.");
            a("Reset achievements", "Сбросить достижения", "Réinitialiser les succès", "Erfolge zurücksetzen", "Restablecer logros", "Azzera obiettivi");
            a("Re-lock every achievement of the current profile. Saves and game progress stay as they are.",
              "Снова закрыть все достижения текущего профиля. Сохранения и прогресс в игре не меняются.",
              "Verrouiller à nouveau tous les succès du profil actuel. Les sauvegardes et la progression ne changent pas.",
              "Alle Erfolge des aktuellen Profils wieder sperren. Spielstände und Fortschritt bleiben unverändert.",
              "Volver a bloquear todos los logros del perfil actual. Las partidas guardadas y el progreso no cambian.",
              "Blocca di nuovo tutti gli obiettivi del profilo attuale. Salvataggi e progressi non cambiano.");
            a("RESET ACHIEVEMENTS", "СБРОС ДОСТИЖЕНИЙ", "RÉINITIALISER LES SUCCÈS", "ERFOLGE ZURÜCKSETZEN", "RESTABLECER LOGROS", "AZZERA OBIETTIVI");
            a("Every achievement of profile {0} will be locked again. This cannot be undone.",
              "Все достижения профиля {0} снова станут закрытыми. Это нельзя отменить.",
              "Tous les succès du profil {0} seront de nouveau verrouillés. Action irréversible.",
              "Alle Erfolge des Profils {0} werden wieder gesperrt. Das lässt sich nicht rückgängig machen.",
              "Todos los logros del perfil {0} volverán a bloquearse. No se puede deshacer.",
              "Tutti gli obiettivi del profilo {0} saranno di nuovo bloccati. Non si può annullare.");
            a("Achievements reset", "Достижения сброшены", "Succès réinitialisés", "Erfolge zurückgesetzt", "Logros restablecidos", "Obiettivi azzerati");
            a("Could not reset the achievements", "Не удалось сбросить достижения", "Impossible de réinitialiser les succès",
              "Erfolge konnten nicht zurückgesetzt werden", "No se pudieron restablecer los logros", "Impossibile azzerare gli obiettivi");
            a("Earned {0}", "Получено {0}", "Obtenu le {0}", "Erhalten am {0}", "Conseguido el {0}", "Ottenuto il {0}");
            a("The achievement list is read from the game's files. Start the game once to see it here.",
              "Список достижений берется из файлов игры: запустите игру один раз, чтобы он появился здесь.",
              "La liste des succès vient des fichiers du jeu : lancez le jeu une fois pour la voir ici.",
              "Die Liste der Erfolge stammt aus den Spieldateien: Starte das Spiel einmal, um sie hier zu sehen.",
              "La lista de logros sale de los archivos del juego: inicia el juego una vez para verla aquí.",
              "L'elenco degli obiettivi viene dai file del gioco: avvia il gioco una volta per vederlo qui.");

            // --- Title bar, main screen ---
            a("Launcher", "Лаунчер", "Lanceur", "Launcher", "Lanzador", "Launcher");
            a("Installation", "Установка", "Installation", "Installation", "Instalación", "Installazione");
            a("Settings", "Настройки", "Paramètres", "Einstellungen", "Ajustes", "Impostazioni");
            a("BACK", "НАЗАД", "RETOUR", "ZURÜCK", "ATRÁS", "INDIETRO");
            a("SETTINGS", "НАСТРОЙКИ", "PARAMÈTRES", "EINSTELLUNGEN", "AJUSTES", "IMPOSTAZIONI");
            a("EXIT", "ВЫХОД", "QUITTER", "BEENDEN", "SALIR", "ESCI");
            a("PLAY", "ИГРАТЬ", "JOUER", "SPIELEN", "JUGAR", "GIOCA");
            a("INSTALL", "УСТАНОВИТЬ", "INSTALLER", "INSTALLIEREN", "INSTALAR", "INSTALLA");
            a("LOOKING FOR A HOST…", "ПОИСК ХОСТА…", "RECHERCHE D'UN HÔTE…", "SUCHE HOST…", "BUSCANDO ANFITRIÓN…", "RICERCA HOST…");
            a("Game not found — click to locate armyoftworecomp.exe",
              "Игра не найдена — нажмите, чтобы указать armyoftworecomp.exe",
              "Jeu introuvable — cliquez pour indiquer armyoftworecomp.exe",
              "Spiel nicht gefunden — klicken, um armyoftworecomp.exe zu wählen",
              "Juego no encontrado — haz clic para buscar armyoftworecomp.exe",
              "Gioco non trovato — clicca per indicare armyoftworecomp.exe");
            a("Controller connected", "Геймпад подключён", "Manette connectée", "Controller verbunden", "Mando conectado", "Controller collegato");
            a("No controller", "Геймпада нет", "Pas de manette", "Kein Controller", "Sin mando", "Nessun controller");
            a("Fullscreen", "Полный экран", "Plein écran", "Vollbild", "Pantalla completa", "Schermo intero");
            a("Window {0}", "Окно {0}", "Fenêtre {0}", "Fenster {0}", "Ventana {0}", "Finestra {0}");

            // --- Updates ---
            a("{0} · up to date", "{0} · актуальная версия", "{0} · à jour", "{0} · aktuell", "{0} · actualizado", "{0} · aggiornato");
            a("{0} · up-to-date", "{0} · актуальная", "{0} · à jour", "{0} · aktuell", "{0} · actualizado", "{0} · aggiornato");
            a("{0} · update available: {1}", "{0} · доступно обновление: {1}", "{0} · mise à jour disponible : {1}",
              "{0} · Update verfügbar: {1}", "{0} · actualización disponible: {1}", "{0} · aggiornamento disponibile: {1}");
            a("UPDATE AVAILABLE", "ДОСТУПНО ОБНОВЛЕНИЕ", "MISE À JOUR DISPONIBLE", "UPDATE VERFÜGBAR", "ACTUALIZACIÓN DISPONIBLE",
              "AGGIORNAMENTO DISPONIBILE");
            a("Version {0} is out, you have {1}. Update now?",
              "Вышла версия {0}, у вас {1}. Обновить сейчас?",
              "La version {0} est sortie, vous avez la {1}. Mettre à jour maintenant ?",
              "Version {0} ist erschienen, Sie haben {1}. Jetzt aktualisieren?",
              "Ya está disponible la versión {0}; tienes la {1}. ¿Actualizar ahora?",
              "È uscita la versione {0}, hai la {1}. Aggiornare ora?");
            a("The launcher downloads and installs it automatically. Your game files, settings and saves are kept.",
              "Лаунчер сам скачает и установит её. Файлы игры, настройки и сохранения останутся.",
              "Le lanceur la télécharge et l'installe lui-même. Fichiers du jeu, paramètres et sauvegardes sont conservés.",
              "Der Launcher lädt und installiert sie selbst. Spieldateien, Einstellungen und Spielstände bleiben erhalten.",
              "El lanzador la descarga e instala solo. Se conservan los archivos del juego, los ajustes y las partidas.",
              "Il launcher la scarica e la installa da solo. File del gioco, impostazioni e salvataggi restano.");
            a("UPDATE", "ОБНОВИТЬ", "METTRE À JOUR", "AKTUALISIEREN", "ACTUALIZAR", "AGGIORNA");
            a("WHAT'S NEW", "ЧТО НОВОГО", "NOUVEAUTÉS", "NEUERUNGEN", "NOVEDADES", "NOVITÀ");
            a("PATCH NOTES", "СПИСОК ИЗМЕНЕНИЙ", "NOTES DE VERSION", "VERSIONSHINWEISE", "NOTAS DE VERSIÓN", "NOTE DI RILASCIO");
            a("CLOSE","ЗАКРЫТЬ", "FERMER", "SCHLIESSEN", "CERRAR", "CHIUDI");
            a("LATER","ПОЗЖЕ", "PLUS TARD", "SPÄTER", "MÁS TARDE", "PIÙ TARDI");
            a("RETRY", "ПОВТОРИТЬ", "RÉESSAYER", "WIEDERHOLEN", "REINTENTAR", "RIPROVA");
            a("UPDATING TO {0}", "ОБНОВЛЕНИЕ ДО {0}", "MISE À JOUR VERS {0}", "UPDATE AUF {0}", "ACTUALIZANDO A {0}", "AGGIORNAMENTO A {0}");
            a("Downloading: {0:0.0} of {1:0.0} MB", "Загрузка: {0:0.0} из {1:0.0} МБ", "Téléchargement : {0:0.0} sur {1:0.0} Mo",
              "Download: {0:0.0} von {1:0.0} MB", "Descargando: {0:0.0} de {1:0.0} MB", "Download: {0:0.0} di {1:0.0} MB");
            a("Downloading: {0:0.0} MB", "Загрузка: {0:0.0} МБ", "Téléchargement : {0:0.0} Mo", "Download: {0:0.0} MB",
              "Descargando: {0:0.0} MB", "Download: {0:0.0} MB");
            a("Installing: {0:0}%", "Установка: {0:0}%", "Installation : {0:0} %", "Installation: {0:0} %", "Instalando: {0:0} %",
              "Installazione: {0:0}%");
            a("The launcher restarts automatically once the update is installed.",
              "Когда обновление установится, лаунчер перезапустится сам.",
              "Le lanceur redémarre de lui-même une fois la mise à jour installée.",
              "Der Launcher startet nach der Installation von selbst neu.",
              "El lanzador se reinicia solo cuando la actualización esté instalada.",
              "Il launcher si riavvia da solo a installazione completata.");
            a("Do not close the launcher.", "Не закрывайте лаунчер.", "Ne fermez pas le lanceur.", "Schließen Sie den Launcher nicht.",
              "No cierres el lanzador.", "Non chiudere il launcher.");
            a("UPDATE FAILED", "ОБНОВЛЕНИЕ НЕ УДАЛОСЬ", "ÉCHEC DE LA MISE À JOUR", "UPDATE FEHLGESCHLAGEN", "LA ACTUALIZACIÓN FALLÓ",
              "AGGIORNAMENTO NON RIUSCITO");
            a("Try again, or download the archive from GitHub and extract it over this folder.",
              "Попробуйте ещё раз или скачайте архив с GitHub и распакуйте поверх этой папки.",
              "Réessayez, ou téléchargez l'archive sur GitHub et extrayez-la par-dessus ce dossier.",
              "Erneut versuchen oder das Archiv von GitHub laden und über diesen Ordner entpacken.",
              "Inténtalo de nuevo o descarga el archivo de GitHub y extráelo sobre esta carpeta.",
              "Riprova, oppure scarica l'archivio da GitHub ed estrailo sopra questa cartella.");
            a("Close the game first.", "Сначала закройте игру.", "Fermez d'abord le jeu.", "Schließen Sie zuerst das Spiel.",
              "Cierra primero el juego.", "Chiudi prima il gioco.");
            a("Could not load the release notes", "Не удалось загрузить список изменений", "Impossible de charger les notes de version",
              "Die Versionshinweise konnten nicht geladen werden", "No se pudieron cargar las notas de la versión",
              "Impossibile caricare le note di rilascio");
            a("Could not load the release list", "Не удалось загрузить список версий", "Impossible de charger la liste des versions",
              "Die Versionsliste konnte nicht geladen werden", "No se pudo cargar la lista de versiones",
              "Impossibile caricare l'elenco delle versioni");
            a("VERSION", "ВЕРСИЯ", "VERSION", "VERSION", "VERSIÓN", "VERSIONE");
            a("VERSIONS", "ВЕРСИИ", "VERSIONS", "VERSIONEN", "VERSIONES", "VERSIONI");
            a("latest", "последняя", "dernière", "neueste", "última", "ultima");
            a("installed", "установлена", "installée", "installiert", "instalada", "installata");
            a("BACK", "НАЗАД", "RETOUR", "ZURÜCK", "ATRÁS", "INDIETRO");
            a("DOWNLOAD", "ЗАГРУЗИТЬ", "TÉLÉCHARGER", "HERUNTERLADEN", "DESCARGAR", "SCARICA");
            a("INSTALL AN OLDER VERSION", "УСТАНОВКА ПРОШЛОЙ ВЕРСИИ", "INSTALLER UNE ANCIENNE VERSION", "ÄLTERE VERSION INSTALLIEREN",
              "INSTALAR UNA VERSIÓN ANTERIOR", "INSTALLA UNA VERSIONE PRECEDENTE");
            a("Go back to {0}? You have {1}.", "Вернуться на {0}? Сейчас у вас {1}.", "Revenir à la {0} ? Vous avez la {1}.",
              "Zu {0} zurückkehren? Sie haben {1}.", "¿Volver a la {0}? Tienes la {1}.", "Tornare alla {0}? Hai la {1}.");

            // --- The AVX1 build (the game for processors without AVX2) ---
            a("AVX1 version", "Версия AVX1", "Version AVX1", "AVX1-Version", "Versión AVX1", "Versione AVX1");
            a("A build of the game for processors without AVX2 (about 25 MB to download), slightly slower. Always on if your processor lacks AVX2. Turn it on to play co-op with someone whose processor lacks AVX2: both players need the same version and the same build.",
              "Сборка игры для процессоров без AVX2 (загрузка около 25 МБ), работает чуть медленнее. Всегда включена, если у вашего процессора нет AVX2. Включите, чтобы играть в кооп с тем, у чьего процессора нет AVX2: у обоих игроков должны совпадать версия и сборка.",
              "Une version du jeu pour les processeurs sans AVX2 (environ 25 Mo à télécharger), un peu plus lente. Toujours activée si votre processeur n'a pas l'AVX2. Activez-la pour jouer en coop avec quelqu'un dont le processeur n'a pas l'AVX2 : les deux joueurs doivent avoir la même version et la même compilation.",
              "Ein Build des Spiels für Prozessoren ohne AVX2 (etwa 25 MB Download), etwas langsamer. Immer an, wenn dein Prozessor kein AVX2 hat. Schalte ihn ein, um Koop mit jemandem zu spielen, dessen Prozessor kein AVX2 hat: Beide Spieler brauchen dieselbe Version und denselben Build.",
              "Una compilación del juego para procesadores sin AVX2 (unos 25 MB de descarga), algo más lenta. Siempre activada si tu procesador no tiene AVX2. Actívala para jugar en cooperativo con alguien cuyo procesador no tenga AVX2: ambos jugadores necesitan la misma versión y la misma compilación.",
              "Una build del gioco per processori senza AVX2 (circa 25 MB da scaricare), un po' più lenta. Sempre attiva se il tuo processore non ha AVX2. Attivala per giocare in cooperativa con chi ha un processore senza AVX2: entrambi i giocatori devono avere la stessa versione e la stessa build.");
            a("AVX1 BUILD", "СБОРКА AVX1", "VERSION AVX1", "AVX1-BUILD", "VERSIÓN AVX1", "BUILD AVX1");
            a("Download the build with AVX1 support for {0}?", "Скачать сборку с поддержкой AVX1 для {0}?", "Télécharger la version compatible AVX1 de la {0} ?",
              "Den Build mit AVX1-Unterstützung für {0} herunterladen?", "¿Descargar la versión compatible con AVX1 de la {0}?", "Scaricare la build con supporto AVX1 della {0}?");
            a("For processors without AVX2, and for co-op with a player whose processor lacks it. About 25 MB.",
              "Для процессоров без AVX2 и для коопа с игроком, у чьего процессора его нет. Около 25 МБ.",
              "Pour les processeurs sans AVX2 et la coop avec un tel joueur. Environ 25 Mo.",
              "Für Prozessoren ohne AVX2 und Koop mit so einem Spieler. Etwa 25 MB.",
              "Para procesadores sin AVX2 y el cooperativo con un jugador así. Unos 25 MB.",
              "Per processori senza AVX2 e la cooperativa con un giocatore così. Circa 25 MB.");
            a("YOUR PROCESSOR DOES NOT SUPPORT AVX2 INSTRUCTIONS", "ВАШ ПРОЦЕССОР НЕ ПОДДЕРЖИВАЕТ ИНСТРУКЦИИ AVX2",
              "VOTRE PROCESSEUR NE PREND PAS EN CHARGE L'AVX2", "IHR PROZESSOR UNTERSTÜTZT KEIN AVX2",
              "TU PROCESADOR NO ADMITE AVX2", "IL TUO PROCESSORE NON SUPPORTA AVX2");
            a("On this processor the game only runs in its AVX1 build. About 25 MB.",
              "На этом процессоре игра работает только в сборке AVX1. Около 25 МБ.",
              "Sur ce processeur, le jeu ne fonctionne que dans sa version AVX1. Environ 25 Mo.",
              "Auf so einem Prozessor läuft das Spiel nur im AVX1-Build. Etwa 25 MB.",
              "En un procesador así el juego solo funciona con su versión AVX1. Unos 25 MB.",
              "Su un processore così il gioco funziona solo con la build AVX1. Circa 25 MB.");
            a("{0} is the newest version with the AVX1 build.", "{0} — последняя версия, у которой есть сборка AVX1.",
              "La {0} est la dernière version avec la version AVX1.", "{0} ist die neueste Version mit AVX1-Build.",
              "La {0} es la última versión con la versión AVX1.", "La {0} è l'ultima versione con la build AVX1.");
            a("No version has the AVX1 build yet", "Пока ни у одной версии нет сборки AVX1",
              "Aucune version n'a encore de version AVX1", "Noch keine Version hat einen AVX1-Build",
              "Ninguna versión tiene aún la versión AVX1", "Nessuna versione ha ancora la build AVX1");
            a("The AVX1 build of this version is installed", "Сборка AVX1 этой версии уже установлена",
              "La version AVX1 de cette version est installée", "Der AVX1-Build dieser Version ist installiert",
              "La versión AVX1 de esta versión está instalada", "La build AVX1 di questa versione è installata");
            a("The AVX1 build is installed", "Сборка AVX1 установлена", "La version AVX1 est installée",
              "Der AVX1-Build ist installiert", "La versión AVX1 está instalada", "La build AVX1 è installata");
            a("This release has no notes", "У этой версии нет описания", "Cette version n'a pas de notes", "Diese Version hat keine Hinweise",
              "Esta versión no tiene notas", "Questa versione non ha note");
            a("Update cancelled","Обновление отменено", "Mise à jour annulée", "Update abgebrochen", "Actualización cancelada",
              "Aggiornamento annullato");
            a("Updated to {0}. Start the launcher again: {1}", "Обновлено до {0}. Запустите лаунчер заново: {1}",
              "Mis à jour vers {0}. Relancez le lanceur : {1}", "Auf {0} aktualisiert. Starten Sie den Launcher neu: {1}",
              "Actualizado a {0}. Vuelve a abrir el lanzador: {1}", "Aggiornato a {0}. Riavvia il launcher: {1}");
            a("Could not open the browser: {0}", "Не удалось открыть браузер: {0}", "Impossible d'ouvrir le navigateur : {0}",
              "Browser konnte nicht geöffnet werden: {0}", "No se pudo abrir el navegador: {0}", "Impossibile aprire il browser: {0}");

            // --- Settings: tabs, hints, common values ---
            a("GRAPHICS", "ГРАФИКА", "GRAPHISMES", "GRAFIK", "GRÁFICOS", "GRAFICA");
            a("CONTROLS", "УПРАВЛЕНИЕ", "COMMANDES", "STEUERUNG", "CONTROLES", "COMANDI");
            a("NETWORK", "СЕТЬ", "RÉSEAU", "NETZWERK", "RED", "RETE");
            a("ADVANCED", "ДОПОЛНИТЕЛЬНО", "AVANCÉ", "ERWEITERT", "AVANZADO", "AVANZATE");
            a("Tabs", "Вкладки", "Onglets", "Tabs", "Pestañas", "Schede");
            a("Select", "Выбрать", "Choisir", "Auswählen", "Elegir", "Seleziona");
            a("Back", "Назад", "Retour", "Zurück", "Atrás", "Indietro");
            a("OFF", "ВЫКЛ", "DÉSACTIVÉ", "AUS", "DESACTIVADO", "DISATTIVATO");
            a("ON", "ВКЛ", "ACTIVÉ", "AN", "ACTIVADO", "ATTIVATO");
            a("NO", "НЕТ", "NON", "NEIN", "NO", "NO");
            a("YES", "ДА", "OUI", "JA", "SÍ", "SÌ");
            a("AUTO", "АВТО", "AUTO", "AUTO", "AUTO", "AUTO");
            a("auto", "авто", "auto", "auto", "auto", "auto");
            a(" ms", " мс", " ms", " ms", " ms", " ms");
            a(" GB", " ГБ", " Go", " GB", " GB", " GB");
            a(" MB", " МБ", " Mo", " MB", " MB", " MB");

            // --- Graphics ---
            a("Language", "Язык", "Langue", "Sprache", "Idioma", "Lingua");
            a("Language of the game (text and voices) and of this launcher. Auto follows the language of Windows. " +
              "Russian and Brazilian Portuguese are text only, with English voices. In co-op both players need the " +
              "same voices: English, Russian and Portuguese play together, the other languages only with the same language.",
              "Язык игры (текст и озвучка) и этого лаунчера. Авто — язык Windows. Русский и португальский (Бразилия) — " +
              "только текст, озвучка английская. В кооперативе у обоих игроков должна быть одна озвучка: английский, " +
              "русский и португальский совместимы, остальные языки — только с таким же.",
              "Langue du jeu (textes et voix) et de ce lanceur. Auto suit la langue de Windows. Le russe ne traduit que " +
              "le texte, les voix restent en anglais. En coop, les deux joueurs doivent avoir les mêmes voix : anglais " +
              "et russe vont ensemble, les autres langues seulement avec la même langue.",
              "Sprache des Spiels (Text und Stimmen) und dieses Launchers. Auto folgt der Sprache von Windows. Russisch " +
              "übersetzt nur den Text, die Stimmen bleiben englisch. Im Koop brauchen beide Spieler dieselben Stimmen: " +
              "Englisch und Russisch passen zusammen, die anderen Sprachen nur mit derselben Sprache.",
              "Idioma del juego (textos y voces) y de este lanzador. Auto sigue el idioma de Windows. El ruso solo " +
              "traduce el texto; las voces siguen en inglés. En cooperativo ambos jugadores necesitan las mismas voces: " +
              "inglés y ruso van juntos, los demás idiomas solo con el mismo idioma.",
              "Lingua del gioco (testi e voci) e di questo launcher. Auto segue la lingua di Windows. Il russo traduce " +
              "solo il testo, le voci restano in inglese. In cooperativa entrambi i giocatori devono avere le stesse " +
              "voci: inglese e russo vanno insieme, le altre lingue solo con la stessa lingua.");
            a("Display mode", "Режим экрана", "Mode d'affichage", "Anzeigemodus", "Modo de pantalla", "Modalità schermo");
            a("FULLSCREEN", "ПОЛНЫЙ ЭКРАН", "PLEIN ÉCRAN", "VOLLBILD", "PANTALLA COMPLETA", "SCHERMO INTERO");
            a("WINDOWED", "В ОКНЕ", "FENÊTRÉ", "FENSTER", "VENTANA", "FINESTRA");
            a("Fullscreen is a borderless window covering the monitor; the desktop mode is not switched. " +
              "A 16:9 picture is letterboxed with black bars.",
              "Полный экран — окно без рамки на весь монитор, режим рабочего стола не переключается. " +
              "Картинка 16:9 дополняется чёрными полосами.",
              "Le plein écran est une fenêtre sans bordure qui couvre le moniteur ; la résolution du bureau ne change " +
              "pas. Une image 16:9 est complétée par des bandes noires.",
              "Vollbild ist ein randloses Fenster über den ganzen Monitor; der Desktopmodus wird nicht umgeschaltet. " +
              "Ein 16:9-Bild bekommt schwarze Balken.",
              "La pantalla completa es una ventana sin bordes que cubre el monitor; el modo del escritorio no cambia. " +
              "Una imagen 16:9 se completa con franjas negras.",
              "Lo schermo intero è una finestra senza bordi che copre il monitor; la modalità del desktop non cambia. " +
              "Un'immagine 16:9 viene completata con bande nere.");
            a("Window size", "Размер окна", "Taille de la fenêtre", "Fenstergröße", "Tamaño de ventana", "Dimensioni finestra");
            a("Window size in screen pixels (windowed mode only). " +
              "The game shrinks a window that does not fit the monitor's work area.",
              "Размер окна в пикселях экрана (только в оконном режиме). Окно, которое не помещается в рабочую " +
              "область монитора, игра уменьшит.",
              "Taille de la fenêtre en pixels d'écran (mode fenêtré uniquement). Le jeu réduit une fenêtre qui ne " +
              "tient pas dans la zone de travail du moniteur.",
              "Fenstergröße in Bildschirmpixeln (nur im Fenstermodus). Ein Fenster, das nicht in den Arbeitsbereich " +
              "des Monitors passt, verkleinert das Spiel.",
              "Tamaño de la ventana en píxeles de pantalla (solo en modo ventana). El juego reduce una ventana que no " +
              "cabe en el área de trabajo del monitor.",
              "Dimensioni della finestra in pixel dello schermo (solo in modalità finestra). Il gioco riduce una " +
              "finestra che non entra nell'area di lavoro del monitor.");
            a("Monitor", "Монитор", "Moniteur", "Monitor", "Monitor", "Monitor");
            a("PRIMARY", "ОСНОВНОЙ", "PRINCIPAL", "PRIMÄR", "PRINCIPAL", "PRINCIPALE");
            a(" (primary)", " (основной)", " (principal)", " (primär)", " (principal)", " (principale)");
            a("The monitor the game opens on.", "На каком мониторе открывается игра.", "Le moniteur sur lequel le jeu s'ouvre.",
              "Auf welchem Monitor das Spiel startet.", "En qué monitor se abre el juego.", "Su quale monitor si apre il gioco.");
            a("Aspect ratio", "Соотношение сторон", "Format d'image", "Seitenverhältnis", "Relación de aspecto", "Proporzioni");
            a("Shape of the picture. Auto follows the window (the monitor in fullscreen), " +
              "with no black bars. 16:9 is what the console had.",
              "Форма картинки. Авто — по окну (в полноэкранном режиме — по монитору), без чёрных полос. " +
              "16:9 — как на консоли.",
              "Forme de l'image. Auto suit la fenêtre (le moniteur en plein écran), sans bandes noires. " +
              "16:9 est le format de la console.",
              "Form des Bildes. Auto folgt dem Fenster (im Vollbild dem Monitor), ohne schwarze Balken. " +
              "16:9 hatte die Konsole.",
              "Forma de la imagen. Auto sigue la ventana (el monitor en pantalla completa), sin franjas negras. " +
              "16:9 es lo que tenía la consola.",
              "Forma dell'immagine. Auto segue la finestra (il monitor a schermo intero), senza bande nere. " +
              "16:9 è quello della console.");
            a("Render resolution", "Разрешение рендера", "Résolution de rendu", "Renderauflösung", "Resolución de renderizado",
              "Risoluzione di rendering");
            a("Internal resolution the game is rendered at (the console original is 720p). " +
              "1.5× is exactly Full HD, pixel for pixel on a 1920×1080 monitor; 2× is sharper and smoother but heavier. " +
              "Use 1× on a weak graphics card; 3× and 4× are for powerful ones.",
              "Внутреннее разрешение, в котором рисуется игра (на консоли — 720p). 1.5× — ровно Full HD, пиксель в " +
              "пиксель на мониторе 1920×1080; 2× чётче и глаже, но тяжелее. 1× — для слабой видеокарты, 3× и 4× — для мощных.",
              "Résolution interne du rendu (720p sur la console). 1.5× correspond exactement au Full HD, pixel pour " +
              "pixel sur un écran 1920×1080 ; 2× est plus net et plus lisse mais plus lourd. 1× pour une carte " +
              "graphique modeste ; 3× et 4× pour les cartes puissantes.",
              "Interne Auflösung, in der das Spiel gerendert wird (auf der Konsole 720p). 1.5× ist genau Full HD, " +
              "pixelgenau auf einem 1920×1080-Monitor; 2× ist schärfer und glatter, aber aufwendiger. 1× für schwache " +
              "Grafikkarten, 3× und 4× für starke.",
              "Resolución interna a la que se renderiza el juego (en la consola, 720p). 1.5× es exactamente Full HD, " +
              "píxel a píxel en un monitor de 1920×1080; 2× es más nítido y suave, pero más exigente. 1× para una " +
              "tarjeta gráfica modesta; 3× y 4× para las potentes.",
              "Risoluzione interna a cui il gioco viene renderizzato (sulla console 720p). 1.5× è esattamente Full HD, " +
              "pixel per pixel su un monitor 1920×1080; 2× è più nitido e fluido ma più pesante. 1× per una scheda " +
              "video debole; 3× e 4× per quelle potenti.");
            a("FPS limit", "Ограничение FPS", "Limite de FPS", "FPS-Limit", "Límite de FPS", "Limite FPS");
            a("Maximum frame rate; the speed of the game itself does not depend on it. " +
              "60 is the most tested option; above ~150 FPS the processor is usually the limit.",
              "Максимальная частота кадров; скорость самой игры от неё не зависит. 60 — самый проверенный вариант; " +
              "выше ~150 FPS обычно упирается в процессор.",
              "Fréquence d'images maximale ; la vitesse du jeu lui-même n'en dépend pas. 60 est l'option la plus " +
              "testée ; au-delà de ~150 FPS, le processeur est généralement la limite.",
              "Höchste Bildrate; die Geschwindigkeit des Spiels selbst hängt nicht davon ab. 60 ist am besten " +
              "getestet; über ~150 FPS begrenzt meist der Prozessor.",
              "Tasa máxima de fotogramas; la velocidad del juego no depende de ella. 60 es la opción más probada; " +
              "por encima de ~150 FPS el límite suele ser el procesador.",
              "Frequenza massima dei fotogrammi; la velocità del gioco non dipende da essa. 60 è l'opzione più " +
              "collaudata; oltre ~150 FPS di solito il limite è il processore.");
            a("FPS counter", "Счётчик FPS", "Compteur de FPS", "FPS-Anzeige", "Contador de FPS", "Contatore FPS");
            a("DETAILED", "ПОДРОБНО", "DÉTAILLÉ", "DETAILLIERT", "DETALLADO", "DETTAGLIATO");
            a("Frame rate in the corner of the screen. Detailed adds frame time, graphics card load and temperature, " +
              "processor load, video and system memory. F2 switches it in the game.",
              "Частота кадров в углу экрана. «Подробно» добавляет время кадра, загрузку и температуру видеокарты, " +
              "загрузку процессора, видеопамять и оперативную память. В игре переключается клавишей F2.",
              "Fréquence d'images dans le coin de l'écran. Détaillé ajoute le temps d'image, la charge et la " +
              "température de la carte graphique, la charge du processeur, la mémoire vidéo et système. F2 le change en jeu.",
              "Bildrate in der Bildschirmecke. Detailliert zeigt zusätzlich Frametime, Auslastung und Temperatur der " +
              "Grafikkarte, Prozessorauslastung, Video- und Arbeitsspeicher. F2 schaltet im Spiel um.",
              "Tasa de fotogramas en la esquina de la pantalla. Detallado añade el tiempo de fotograma, la carga y " +
              "temperatura de la tarjeta gráfica, la carga del procesador y la memoria de vídeo y del sistema. F2 lo cambia en el juego.",
              "Frequenza dei fotogrammi nell'angolo dello schermo. Dettagliato aggiunge tempo del fotogramma, carico e " +
              "temperatura della scheda video, carico del processore, memoria video e di sistema. F2 lo cambia nel gioco.");
            a("Vertical sync", "Вертикальная синхронизация", "Synchro verticale", "Vertikale Synchronisation",
              "Sincronización vertical", "Sincronizzazione verticale");
            a("Frames wait for the monitor's refresh: no tearing, but the frame rate stays at or below the refresh rate " +
              "and the input lag grows a little.",
              "Кадры ждут обновления монитора: без разрывов, но частота кадров не выше частоты монитора, " +
              "а задержка ввода немного растёт.",
              "Les images attendent le rafraîchissement de l'écran : pas de déchirure, mais la fréquence d'images ne " +
              "dépasse pas celle de l'écran et la latence augmente un peu.",
              "Bilder warten auf die Bildwiederholung des Monitors: kein Tearing, aber die Bildrate bleibt höchstens " +
              "bei der Bildwiederholrate und die Eingabeverzögerung steigt etwas.",
              "Los fotogramas esperan al refresco del monitor: sin tearing, pero la tasa no supera la del monitor " +
              "y la latencia de entrada aumenta un poco.",
              "I fotogrammi attendono l'aggiornamento del monitor: niente tearing, ma la frequenza non supera quella " +
              "del monitor e la latenza dell'input cresce un po'.");
            a("Anisotropic filtering", "Анизотропная фильтрация", "Filtrage anisotrope", "Anisotrope Filterung",
              "Filtrado anisotrópico", "Filtro anisotropico");
            a("Anti-aliasing", "Сглаживание", "Anticrénelage", "Kantenglättung", "Antialiasing", "Antialiasing");
            a("Smooths jagged edges. FXAA is the fastest and slightly soft; SMAA is sharper. " +
              "On top of the render resolution.",
              "Сглаживает «лесенки» на краях. FXAA самое быстрое и чуть размывает; SMAA чётче. " +
              "Работает поверх разрешения рендера.",
              "Lisse les bords crénelés. FXAA est le plus rapide et un peu flou ; SMAA est plus net. " +
              "S'ajoute à la résolution de rendu.",
              "Glättet gezackte Kanten. FXAA ist am schnellsten und leicht weich; SMAA ist schärfer. " +
              "Zusätzlich zur Renderauflösung.",
              "Suaviza los bordes dentados. FXAA es el más rápido y algo suave; SMAA es más nítido. " +
              "Se suma a la resolución de renderizado.",
              "Ammorbidisce i bordi seghettati. FXAA è il più veloce e un po' morbido; SMAA è più nitido. " +
              "Si aggiunge alla risoluzione di rendering.");
            a("Ambient occlusion", "Затенение окружения (AO)", "Occlusion ambiante", "Umgebungsverdeckung",
              "Oclusión ambiental", "Occlusione ambientale");
            a("Soft contact shadows in corners and where objects meet. SSAO is the lightest, HBAO is more defined, " +
              "GTAO is the most accurate and the heaviest.",
              "Мягкие контактные тени в углах и там, где предметы соприкасаются. SSAO самое лёгкое, HBAO выразительнее, " +
              "GTAO самое точное и самое тяжёлое.",
              "Ombres de contact douces dans les coins et là où les objets se touchent. SSAO est le plus léger, HBAO " +
              "plus marqué, GTAO le plus précis et le plus lourd.",
              "Weiche Kontaktschatten in Ecken und wo Objekte sich berühren. SSAO ist am leichtesten, HBAO deutlicher, " +
              "GTAO am genauesten und am aufwendigsten.",
              "Sombras de contacto suaves en las esquinas y donde se tocan los objetos. SSAO es el más ligero, HBAO " +
              "más marcado, GTAO el más preciso y el más pesado.",
              "Ombre di contatto morbide negli angoli e dove gli oggetti si toccano. SSAO è il più leggero, HBAO più " +
              "marcato, GTAO il più preciso e il più pesante.");
            a("Motion blur", "Размытие в движении", "Flou de mouvement", "Bewegungsunschärfe", "Desenfoque de movimiento",
              "Sfocatura di movimento");
            a("Blur from camera movement that looks the same at any frame rate. Your character, close to the camera, stays sharp.",
              "Размытие от движения камеры, одинаковое при любой частоте кадров. Ваш персонаж рядом с камерой остаётся чётким.",
              "Flou dû au mouvement de la caméra, identique à toute fréquence d'images. Votre personnage près de la " +
              "caméra reste net.",
              "Unschärfe durch Kamerabewegung, gleich bei jeder Bildrate. Ihre Figur nahe der Kamera bleibt scharf.",
              "Desenfoque por el movimiento de la cámara, igual a cualquier tasa de fotogramas. Tu personaje cerca " +
              "de la cámara sigue nítido.",
              "Sfocatura dal movimento della telecamera, uguale a qualsiasi frequenza. Il tuo personaggio vicino alla " +
              "telecamera resta nitido.");
            a("Depth of field", "Глубина резкости", "Profondeur de champ", "Tiefenschärfe", "Profundidad de campo",
              "Profondità di campo");
            a("Objects far behind the point you aim at go out of focus; the focus follows the crosshair.",
              "То, что далеко позади точки прицеливания, уходит из фокуса; фокус следует за прицелом.",
              "Ce qui est loin derrière le point visé devient flou ; la mise au point suit le réticule.",
              "Was weit hinter dem Zielpunkt liegt, wird unscharf; der Fokus folgt dem Fadenkreuz.",
              "Lo que queda muy por detrás del punto al que apuntas se desenfoca; el enfoque sigue a la mira.",
              "Ciò che sta molto dietro il punto mirato va fuori fuoco; la messa a fuoco segue il mirino.");
            a("Field of view", "Поле зрения", "Champ de vision", "Sichtfeld", "Campo de visión", "Campo visivo");
            a("Field of view on foot. The game's default is 70°.", "Поле зрения пешком. В оригинале 70°.",
              "La largeur de la vue à pied. Celle du jeu : 70°.", "Wie weit die Sicht zu Fuß ist. Im Spiel 70°.",
              "La amplitud de la vista a pie. La del juego es 70°.", "Ampiezza della visuale a piedi. Quella del gioco è 70°.");
            a("Aiming zoom", "Сужение при прицеливании", "Zoom en visant", "Zoom beim Zielen", "Zoom al apuntar", "Zoom mirando");
            a("How much aiming zooms in: 1 is the game's default, 0 is no zoom. Does not affect the sniper scope.",
              "Насколько прицеливание приближает обзор: 1 как в игре, 0 без приближения. На снайперский прицел не влияет.",
              "À quel point viser rétrécit la vue : 1 comme le jeu, 0 pas du tout. Pas la lunette.",
              "Wie stark Zielen die Sicht verengt: 1 wie im Spiel, 0 gar nicht. Nicht das Zielfernrohr.",
              "Cuánto estrecha la vista apuntar: 1 como en el juego, 0 nada. No la mira telescópica.",
              "Quanto mirare restringe la visuale: 1 come nel gioco, 0 per niente. Non il mirino.");
            a("Camera shake", "Тряска камеры", "Tremblement de la caméra", "Kamerawackeln", "Temblor de cámara", "Tremolio della telecamera");
            a("Camera shake strength: 1 is the game's default, 0 turns it off. Bullet spread is unchanged.",
              "Сила тряски камеры: 1 как в игре, 0 без тряски. Разброс пуль не меняется.",
              "À quel point la vue tremble : 1 comme le jeu, 0 pas du tout. Les balles vont au même endroit.",
              "Wie stark die Sicht wackelt: 1 wie im Spiel, 0 gar nicht. Die Kugeln fliegen wie zuvor.",
              "Cuánto tiembla la vista: 1 como en el juego, 0 nada. Las balas van al mismo sitio.",
              "Quanto trema la visuale: 1 come nel gioco, 0 per niente. I proiettili vanno dove andavano.");
            a("Shadow resolution", "Разрешение теней", "Résolution des ombres", "Schattenauflösung",
              "Resolución de sombras", "Risoluzione delle ombre");
            a("Sharpness of shadow edges. Auto follows the render resolution (the console had 768). " +
              "4096 needs about 150 MB more video memory.",
              "Чёткость краёв теней. Авто следует за разрешением рендера (на консоли было 768). " +
              "4096 требует примерно на 150 МБ больше видеопамяти.",
              "Netteté des bords des ombres. Auto suit la résolution de rendu (la console avait 768). " +
              "4096 demande environ 150 Mo de mémoire vidéo en plus.",
              "Schärfe der Schattenkanten. Auto folgt der Renderauflösung (die Konsole hatte 768). " +
              "4096 braucht etwa 150 MB mehr Videospeicher.",
              "Nitidez de los bordes de las sombras. Auto sigue la resolución de renderizado (la consola tenía 768). " +
              "4096 necesita unos 150 MB más de memoria de vídeo.",
              "Nitidezza dei bordi delle ombre. Auto segue la risoluzione di rendering (la console aveva 768). " +
              "4096 richiede circa 150 MB di memoria video in più.");
            a("LOW", "НИЗКО", "FAIBLE", "NIEDRIG", "BAJO", "BASSO");
            a("HIGH", "ВЫСОКО", "ÉLEVÉ", "HOCH", "ALTO", "ALTO");
            a("Sharper textures at oblique angles (16×). Almost no performance cost.",
              "Чёткие текстуры под углом (16×). Почти не влияет на производительность.",
              "Textures plus nettes en biais (16×). Ne coûte presque rien en performances.",
              "Schärfere Texturen in Schräglage (16×). Kostet kaum Leistung.",
              "Texturas más nítidas en ángulo (16×). Casi no afecta al rendimiento.",
              "Texture più nitide viste di sbieco (16×). Non costa quasi nulla in prestazioni.");

            // --- Controls ---
            a("Mouse aiming", "Прицеливание мышью", "Visée à la souris", "Zielen mit der Maus", "Apuntar con el ratón",
              "Mira con il mouse");
            a("The mouse turns the camera directly, as in PC shooters. When off, the mouse emulates the gamepad's right stick.",
              "Мышь поворачивает камеру напрямую, как в шутерах на ПК. Если выключено, мышь работает как правый стик геймпада.",
              "La souris tourne directement la caméra, comme dans les jeux de tir sur PC. Désactivé, la souris agit " +
              "comme le stick droit de la manette.",
              "Die Maus dreht die Kamera direkt wie in PC-Shootern. Ausgeschaltet wirkt die Maus wie der rechte Stick " +
              "des Controllers.",
              "El ratón gira la cámara directamente, como en los shooters de PC. Desactivado, el ratón actúa como el " +
              "stick derecho del mando.",
              "Il mouse gira la telecamera direttamente, come negli sparatutto per PC. Se disattivato, il mouse fa da " +
              "levetta destra del controller.");
            a("Mouse sensitivity", "Чувствительность мыши", "Sensibilité de la souris", "Mausempfindlichkeit",
              "Sensibilidad del ratón", "Sensibilità del mouse");
            a("How fast the mouse turns the camera. 1.0 is 0.022° per mouse count (as in Source/Quake); the default is 2.0.",
              "Как быстро мышь поворачивает камеру. 1.0 — 0.022° на отсчёт мыши (как в Source/Quake); по умолчанию 2.0.",
              "Vitesse à laquelle la souris tourne la caméra. 1.0 = 0.022° par impulsion (comme dans Source/Quake) ; " +
              "par défaut 2.0.",
              "Wie schnell die Maus die Kamera dreht. 1.0 sind 0.022° pro Mauszählung (wie in Source/Quake); Standard ist 2.0.",
              "Lo rápido que el ratón gira la cámara. 1.0 son 0.022° por cuenta del ratón (como en Source/Quake); " +
              "por defecto, 2.0.",
              "Quanto velocemente il mouse gira la telecamera. 1.0 equivale a 0.022° per conteggio del mouse (come in " +
              "Source/Quake); il predefinito è 2.0.");
            a("Sensitivity when aiming", "Чувствительность при прицеливании", "Sensibilité en visée",
              "Empfindlichkeit beim Zielen", "Sensibilidad al apuntar", "Sensibilità in mira");
            a("Sensitivity multiplier while aiming (right button, scopes). Zoom is already compensated, so 1.0 feels the same as hip fire.",
              "Множитель при прицеливании (правая кнопка, оптика). Поворот уже учитывает зум; 1.0 ощущается так же, " +
              "как без прицеливания.",
              "Multiplicateur en visée (bouton droit, lunettes). La rotation tient déjà compte du zoom ; 1.0 donne la " +
              "même sensation que sans viser.",
              "Faktor beim Zielen (rechte Maustaste, Zielfernrohre). Die Drehung berücksichtigt den Zoom bereits; " +
              "1.0 fühlt sich wie ohne Zielen an.",
              "Multiplicador al apuntar (botón derecho, miras). El giro ya tiene en cuenta el zoom; 1.0 se siente " +
              "igual que sin apuntar.",
              "Moltiplicatore durante la mira (tasto destro, mirini). La rotazione tiene già conto dello zoom; 1.0 si " +
              "sente come senza mirare.");
            a("Invert Y axis", "Инверсия оси Y", "Inverser l'axe Y", "Y-Achse umkehren", "Invertir eje Y", "Inverti asse Y");
            a("Moving the mouse up looks down (applied on top of the game's own invert option).",
              "Мышь вверх — взгляд вниз (поверх настройки инверсии в самой игре).",
              "Souris vers le haut = regard vers le bas (en plus du réglage d'inversion du jeu).",
              "Maus nach oben blickt nach unten (zusätzlich zur Invertierung im Spiel selbst).",
              "Ratón hacia arriba mira hacia abajo (además del ajuste de inversión del propio juego).",
              "Mouse in alto guarda in basso (in aggiunta all'inversione impostata nel gioco).");
            a("Aim assist", "Помощь в прицеливании", "Aide à la visée", "Zielhilfe", "Asistencia de apuntado", "Assistenza alla mira");
            a("While aiming, the camera starts on the nearest target and shots are pulled onto targets near the crosshair. " +
              "In co-op each player keeps their own setting.",
              "При прицеливании камера сразу наводится на ближайшую цель, а выстрелы притягиваются к целям рядом с прицелом. " +
              "В кооперативе у каждого игрока своя настройка.",
              "En visant, la caméra se place sur la cible la plus proche et les tirs sont attirés vers les cibles près du réticule. " +
              "En coopération, chaque joueur garde son propre réglage.",
              "Beim Zielen springt die Kamera auf das nächste Ziel und Schüsse werden zu Zielen nahe dem Fadenkreuz gezogen. " +
              "Im Koop behält jeder Spieler seine eigene Einstellung.",
              "Al apuntar, la cámara empieza sobre el objetivo más cercano y los disparos se desvían hacia objetivos cerca de la mira. " +
              "En cooperativo cada jugador mantiene su propio ajuste.",
              "Mirando, la telecamera parte dal bersaglio più vicino e i colpi vengono attratti dai bersagli vicini al mirino. " +
              "In cooperativa ogni giocatore mantiene la propria impostazione.");
            a("Toggle aim", "Прицеливание переключением", "Visée par bascule", "Zielen umschalten",
              "Apuntar alternando", "Mira a commutazione");
            a("One press of aim (right mouse button, LT) starts aiming, the next press ends it, instead of holding " +
              "the button. On foot, on turrets and at a vehicle's gun; not at the wheel.",
              "Одно нажатие прицела (правая кнопка мыши, LT) включает прицеливание, следующее выключает — держать " +
              "кнопку не нужно. Пешком, на турелях и у оружия техники; не за рулём.",
              "Un appui sur viser (bouton droit, LT) commence la visée, l'appui suivant l'arrête, au lieu de " +
              "maintenir le bouton. À pied, sur les tourelles et aux armes des véhicules ; pas au volant.",
              "Ein Druck auf Zielen (rechte Maustaste, LT) startet das Zielen, der nächste beendet es, statt die " +
              "Taste zu halten. Zu Fuß, an Geschütztürmen und an Fahrzeugwaffen; nicht am Steuer.",
              "Una pulsación de apuntar (botón derecho, LT) empieza a apuntar y la siguiente lo termina, en vez de " +
              "mantener el botón. A pie, en torretas y en armas de vehículos; no al volante.",
              "Una pressione di mira (tasto destro, LT) inizia a mirare, la successiva smette, invece di tenere " +
              "premuto il tasto. A piedi, sulle torrette e alle armi dei veicoli; non alla guida.");
            a("Mouse in vehicles and turrets", "Мышь в технике и турелях", "Souris dans véhicules et tourelles",
              "Maus in Fahrzeugen und Geschützen", "Ratón en vehículos y torretas", "Mouse su veicoli e torrette");
            a("Where the camera cannot be turned directly (turrets, vehicles, menus) the mouse acts as the right stick; " +
              "this is its sensitivity.",
              "Где камеру нельзя повернуть напрямую (турели, техника, меню), мышь работает как правый стик; это его " +
              "чувствительность.",
              "Là où la caméra ne peut pas être tournée directement (tourelles, véhicules, menus), la souris agit " +
              "comme le stick droit ; voici sa sensibilité.",
              "Wo sich die Kamera nicht direkt drehen lässt (Geschütze, Fahrzeuge, Menüs), wirkt die Maus wie der " +
              "rechte Stick; das ist seine Empfindlichkeit.",
              "Donde la cámara no se puede girar directamente (torretas, vehículos, menús), el ratón actúa como stick " +
              "derecho; esta es su sensibilidad.",
              "Dove la telecamera non si può girare direttamente (torrette, veicoli, menu) il mouse fa da levetta " +
              "destra; questa è la sua sensibilità.");

            // --- Keyboard, Gamepad, Split-screen ---
            a("KEYBOARD", "КЛАВИАТУРА", "CLAVIER", "TASTATUR", "TECLADO", "TASTIERA");
            a("GAMEPAD", "ГЕЙМПАД", "MANETTE", "CONTROLLER", "MANDO", "CONTROLLER");
            a("SPLIT-SCREEN", "РАЗДЕЛЁННЫЙ ЭКРАН", "ÉCRAN PARTAGÉ", "SPLITSCREEN", "PANTALLA DIVIDIDA", "SCHERMO CONDIVISO");
            a("Keys and mouse buttons: the Keyboard tab. Gamepad buttons and sticks: the Gamepad tab. " +
              "Two players on one PC: the Split-Screen tab.",
              "Клавиши и кнопки мыши — вкладка «Клавиатура». Кнопки и стики геймпада — вкладка «Геймпад». " +
              "Двое игроков на одном ПК — вкладка «Разделённый экран».",
              "Touches et boutons de la souris : onglet Clavier. Boutons et sticks de la manette : onglet Manette. " +
              "Deux joueurs sur un PC : onglet Écran partagé.",
              "Tasten und Maustasten: Reiter Tastatur. Controller-Tasten und Sticks: Reiter Controller. " +
              "Zwei Spieler an einem PC: Reiter Splitscreen.",
              "Teclas y botones del ratón: pestaña Teclado. Botones y sticks del mando: pestaña Mando. " +
              "Dos jugadores en un PC: pestaña Pantalla dividida.",
              "Tasti e pulsanti del mouse: scheda Tastiera. Pulsanti e levette del controller: scheda Controller. " +
              "Due giocatori su un PC: scheda Schermo condiviso.");
            a("Enter or click: press the new key or mouse button (hold Shift / Ctrl / Alt for a combination). " +
              "→ or +: add one more key. Delete or ×: clear. Waiting stops after a few seconds.",
              "Enter или щелчок — нажмите новую клавишу или кнопку мыши (с Shift / Ctrl / Alt — сочетание). " +
              "→ или + — добавить ещё одну клавишу. Delete или × — очистить. Ожидание закончится само через несколько секунд.",
              "Entrée ou clic : appuyez sur la nouvelle touche ou le bouton de la souris (avec Maj / Ctrl / Alt : une combinaison). " +
              "→ ou + : ajouter une touche. Suppr ou × : effacer. L'attente s'arrête au bout de quelques secondes.",
              "Enter oder Klick: die neue Taste oder Maustaste drücken (mit Umschalt / Strg / Alt: eine Kombination). " +
              "→ oder +: eine weitere Taste. Entf oder ×: löschen. Das Warten endet nach ein paar Sekunden.",
              "Intro o clic: pulsa la nueva tecla o botón del ratón (con Mayús / Ctrl / Alt: una combinación). " +
              "→ o +: añadir otra tecla. Supr o ×: borrar. La espera termina a los pocos segundos.",
              "Invio o clic: premi il nuovo tasto o pulsante del mouse (con Maiusc / Ctrl / Alt: una combinazione). " +
              "→ o +: aggiungi un altro tasto. Canc o ×: cancella. L'attesa finisce dopo qualche secondo.");
            a("←→: choose the gamepad control that presses this button in the game. Enter or click: press it " +
              "on the gamepad (Xbox controllers). Applies to every gamepad; the game still shows the Xbox buttons.",
              "←→ — выбрать, какая кнопка геймпада нажимает эту кнопку в игре. Enter или щелчок — нажать её " +
              "на геймпаде (контроллеры Xbox). Действует на все геймпады; в игре по-прежнему показываются кнопки Xbox.",
              "←→ : choisir la commande de la manette qui appuie sur ce bouton dans le jeu. Entrée ou clic : l'appuyer " +
              "sur la manette (manettes Xbox). Vaut pour toutes les manettes ; le jeu affiche toujours les boutons Xbox.",
              "←→: wählen, welches Bedienelement des Controllers diese Taste im Spiel drückt. Enter oder Klick: es " +
              "am Controller drücken (Xbox-Controller). Gilt für alle Controller; das Spiel zeigt weiter die Xbox-Tasten.",
              "←→: elige el control del mando que pulsa este botón en el juego. Intro o clic: púlsalo " +
              "en el mando (mandos de Xbox). Vale para todos los mandos; el juego sigue mostrando los botones de Xbox.",
              "←→: scegli il comando del controller che preme questo pulsante nel gioco. Invio o clic: premilo " +
              "sul controller (controller Xbox). Vale per tutti i controller; il gioco mostra ancora i pulsanti Xbox.");
            a("PRESS A KEY… {0}", "НАЖМИТЕ КЛАВИШУ… {0}", "APPUYEZ SUR UNE TOUCHE… {0}", "TASTE DRÜCKEN… {0}",
              "PULSA UNA TECLA… {0}", "PREMI UN TASTO… {0}");
            a("PRESS A BUTTON… {0}", "НАЖМИТЕ КНОПКУ… {0}", "APPUYEZ SUR UN BOUTON… {0}", "TASTE DRÜCKEN… {0}",
              "PULSA UN BOTÓN… {0}", "PREMI UN PULSANTE… {0}");
            a("LMB", "ЛКМ", "CLIC G", "LMT", "CLIC IZQ", "TASTO SIN");
            a("RMB", "ПКМ", "CLIC D", "RMT", "CLIC DER", "TASTO DES");
            a("MMB", "СКМ", "CLIC M", "MMT", "CLIC CEN", "TASTO CEN");
            a("MOUSE 4", "МЫШЬ 4", "SOURIS 4", "MAUS 4", "RATÓN 4", "MOUSE 4");
            a("MOUSE 5", "МЫШЬ 5", "SOURIS 5", "MAUS 5", "RATÓN 5", "MOUSE 5");
            a("Move forward", "Вперёд", "Avancer", "Vorwärts", "Avanzar", "Avanti");
            a("Move back", "Назад", "Reculer", "Rückwärts", "Retroceder", "Indietro");
            a("Move left", "Влево", "Aller à gauche", "Nach links", "Izquierda", "Sinistra");
            a("Move right", "Вправо", "Aller à droite", "Nach rechts", "Derecha", "Destra");
            a("Crouch (L3)", "Присесть (L3)", "S'accroupir (L3)", "Ducken (L3)", "Agacharse (L3)", "Accovacciati (L3)");
            a("Fire (RT)", "Огонь (RT)", "Tirer (RT)", "Feuern (RT)", "Disparar (RT)", "Fuoco (RT)");
            a("Aim (LT)", "Прицел (LT)", "Viser (LT)", "Zielen (LT)", "Apuntar (LT)", "Mira (LT)");
            a("Reload (X)", "Перезарядка (X)", "Recharger (X)", "Nachladen (X)", "Recargar (X)", "Ricarica (X)");
            a("Roll / cover / vault (Y)", "Кувырок / укрытие / перелезть (Y)", "Roulade / couvert / franchir (Y)",
              "Rolle / Deckung / Überspringen (Y)", "Rodar / cobertura / saltar (Y)", "Capriola / copertura / scavalca (Y)");
            a("Use / heal / confirm (A)", "Действие / лечить / выбор (A)", "Utiliser / soigner / valider (A)",
              "Benutzen / heilen / bestätigen (A)", "Usar / curar / aceptar (A)", "Usa / cura / conferma (A)");
            a("Cancel / back (B)", "Отмена / назад (B)", "Annuler / retour (B)", "Abbrechen / zurück (B)",
              "Cancelar / atrás (B)", "Annulla / indietro (B)");
            a("Inventory (LB)", "Инвентарь (LB)", "Inventaire (LB)", "Inventar (LB)", "Inventario (LB)", "Inventario (LB)");
            a("Co-op commands (RB)", "Кооп-команды (RB)", "Commandes coop (RB)", "Koop-Befehle (RB)",
              "Órdenes cooperativas (RB)", "Comandi cooperativa (RB)");
            a("Right stick press (R3)", "Нажатие правого стика (R3)", "Clic du stick droit (R3)", "Rechter Stick drücken (R3)",
              "Pulsar stick derecho (R3)", "Pressione levetta destra (R3)");
            a("D-pad up: advance / primary weapon", "Крестовина вверх: вперёд / основное оружие",
              "Croix haut : avancer / arme principale", "Steuerkreuz oben: vorrücken / Primärwaffe",
              "Cruceta arriba: avanzar / arma principal", "Croce su: avanza / arma primaria");
            a("D-pad down: partner view / grenades", "Крестовина вниз: вид напарника / гранаты",
              "Croix bas : vue du partenaire / grenades", "Steuerkreuz unten: Partnersicht / Granaten",
              "Cruceta abajo: vista del compañero / granadas", "Croce giù: vista compagno / granate");
            a("D-pad left: regroup / secondary weapon", "Крестовина влево: ко мне / дополнительное оружие",
              "Croix gauche : regroupement / arme secondaire", "Steuerkreuz links: sammeln / Sekundärwaffe",
              "Cruceta izquierda: reagruparse / arma secundaria", "Croce sinistra: raggruppa / arma secondaria");
            a("D-pad right: hold position / special weapon", "Крестовина вправо: стоять / особое оружие",
              "Croix droite : tenir la position / arme spéciale", "Steuerkreuz rechts: Position halten / Spezialwaffe",
              "Cruceta derecha: mantener posición / arma especial", "Croce destra: mantieni posizione / arma speciale");
            a("Look up (right stick)", "Взгляд вверх (правый стик)", "Regarder en haut (stick droit)", "Nach oben sehen (rechter Stick)",
              "Mirar arriba (stick derecho)", "Guarda su (levetta destra)");
            a("Look down (right stick)", "Взгляд вниз (правый стик)", "Regarder en bas (stick droit)", "Nach unten sehen (rechter Stick)",
              "Mirar abajo (stick derecho)", "Guarda giù (levetta destra)");
            a("Look left (right stick)", "Взгляд влево (правый стик)", "Regarder à gauche (stick droit)", "Nach links sehen (rechter Stick)",
              "Mirar a la izquierda (stick derecho)", "Guarda a sinistra (levetta destra)");
            a("Look right (right stick)", "Взгляд вправо (правый стик)", "Regarder à droite (stick droit)", "Nach rechts sehen (rechter Stick)",
              "Mirar a la derecha (stick derecho)", "Guarda a destra (levetta destra)");
            a("GPS (Back)", "GPS (Back)", "GPS (Back)", "GPS (Back)", "GPS (Back)", "GPS (Back)");
            a("Pause (Start)", "Пауза (Start)", "Pause (Start)", "Pause (Start)", "Pausa (Start)", "Pausa (Start)");
            a("Guide button", "Кнопка Guide", "Bouton Guide", "Guide-Taste", "Botón Guía", "Pulsante Guida");
            a("Key bindings", "Назначение клавиш", "Touches", "Tastenbelegung", "Teclas", "Tasti");
            a("Return every key to the default layout (WASD, mouse).", "Вернуть все клавиши по умолчанию (WASD, мышь).",
              "Remettre toutes les touches par défaut (WASD, souris).", "Alle Tasten auf die Standardbelegung (WASD, Maus) zurücksetzen.",
              "Devolver todas las teclas a la distribución por defecto (WASD, ratón).",
              "Riporta tutti i tasti alla disposizione predefinita (WASD, mouse).");
            a("Default keys restored", "Клавиши по умолчанию восстановлены", "Touches par défaut rétablies",
              "Standardtasten wiederhergestellt", "Teclas por defecto restablecidas", "Tasti predefiniti ripristinati");
            a("A: use / confirm", "A: действие / выбор", "A : utiliser / valider", "A: benutzen / bestätigen", "A: usar / aceptar",
              "A: usa / conferma");
            a("B: cancel / back", "B: отмена / назад", "B : annuler / retour", "B: abbrechen / zurück", "B: cancelar / atrás",
              "B: annulla / indietro");
            a("X: reload", "X: перезарядка", "X : recharger", "X: nachladen", "X: recargar", "X: ricarica");
            a("Y: roll / cover / vault", "Y: кувырок / укрытие / перелезть", "Y : roulade / couvert / franchir",
              "Y: Rolle / Deckung / Überspringen", "Y: rodar / cobertura / saltar", "Y: capriola / copertura / scavalca");
            a("RT: fire", "RT: огонь", "RT : tirer", "RT: feuern", "RT: disparar", "RT: fuoco");
            a("LT: aim", "LT: прицел", "LT : viser", "LT: zielen", "LT: apuntar", "LT: mira");
            a("LB: inventory", "LB: инвентарь", "LB : inventaire", "LB: Inventar", "LB: inventario", "LB: inventario");
            a("RB: co-op commands", "RB: кооп-команды", "RB : commandes coop", "RB: Koop-Befehle", "RB: órdenes cooperativas",
              "RB: comandi cooperativa");
            a("L3: crouch", "L3: присесть", "L3 : s'accroupir", "L3: ducken", "L3: agacharse", "L3: accovacciati");
            a("D-pad up", "Крестовина вверх", "Croix haut", "Steuerkreuz oben", "Cruceta arriba", "Croce su");
            a("D-pad down", "Крестовина вниз", "Croix bas", "Steuerkreuz unten", "Cruceta abajo", "Croce giù");
            a("D-pad left", "Крестовина влево", "Croix gauche", "Steuerkreuz links", "Cruceta izquierda", "Croce sinistra");
            a("D-pad right", "Крестовина вправо", "Croix droite", "Steuerkreuz rechts", "Cruceta derecha", "Croce destra");
            a("Back: GPS", "Back: GPS", "Back : GPS", "Back: GPS", "Back: GPS", "Back: GPS");
            a("Start: pause", "Start: пауза", "Start : pause", "Start: Pause", "Start: pausa", "Start: pausa");
            a("LEFT STICK", "ЛЕВЫЙ СТИК", "STICK GAUCHE", "LINKER STICK", "STICK IZQUIERDO", "LEVETTA SINISTRA");
            a("RIGHT STICK", "ПРАВЫЙ СТИК", "STICK DROIT", "RECHTER STICK", "STICK DERECHO", "LEVETTA DESTRA");
            a("Movement (left stick)", "Движение (левый стик)", "Déplacement (stick gauche)", "Bewegung (linker Stick)",
              "Movimiento (stick izquierdo)", "Movimento (levetta sinistra)");
            a("Camera (right stick)", "Камера (правый стик)", "Caméra (stick droit)", "Kamera (rechter Stick)",
              "Cámara (stick derecho)", "Telecamera (levetta destra)");
            a("The gamepad stick that moves the character. Change both to swap the sticks.",
              "Стик геймпада, которым двигается персонаж. Поменяйте оба, чтобы переставить стики местами.",
              "Quel stick de la manette déplace le personnage. Échangez les deux pour jouer avec les sticks inversés.",
              "Welcher Stick des Controllers die Figur bewegt. Beide tauschen, um mit vertauschten Sticks zu spielen.",
              "Qué stick del mando mueve al personaje. Cambia los dos para jugar con los sticks intercambiados.",
              "Quale levetta del controller muove il personaggio. Scambia entrambe per giocare con le levette invertite.");
            a("The gamepad stick that turns the camera and aims.", "Стик геймпада, которым поворачивается камера и ведётся прицеливание.",
              "Quel stick de la manette tourne la caméra et vise.", "Welcher Stick des Controllers die Kamera dreht und zielt.",
              "Qué stick del mando gira la cámara y apunta.", "Quale levetta del controller gira la telecamera e mira.");
            a("Invert movement stick Y", "Инверсия Y стика движения", "Inverser l'axe Y du déplacement", "Bewegungsstick Y umkehren",
              "Invertir eje Y del movimiento", "Inverti asse Y del movimento");
            a("Invert camera stick Y", "Инверсия Y стика камеры", "Inverser l'axe Y de la caméra", "Kamerastick Y umkehren",
              "Invertir eje Y de la cámara", "Inverti asse Y della telecamera");
            a("Pushing the movement stick up walks backwards.", "Стик движения вверх — идти назад.",
              "Pousser le stick de déplacement vers le haut fait reculer.", "Bewegungsstick nach oben geht rückwärts.",
              "Arriba en el stick de movimiento camina hacia atrás.", "Su sulla levetta di movimento cammina all'indietro.");
            a("Pushing the camera stick up looks down (applied on top of the game's own Invert Y option).",
              "Стик камеры вверх — взгляд вниз (поверх настройки инверсии Y в самой игре).",
              "Pousser le stick de caméra vers le haut fait regarder en bas (en plus de l'option Inverser Y du jeu).",
              "Kamerastick nach oben sieht nach unten (zusätzlich zur Option Y umkehren im Spiel).",
              "Arriba en el stick de cámara mira abajo (además de la opción Invertir Y del propio juego).",
              "Su sulla levetta della telecamera guarda in basso (oltre all'opzione Inverti Y del gioco).");
            a("Gamepad layout", "Раскладка геймпада", "Disposition de la manette", "Controller-Belegung", "Distribución del mando",
              "Disposizione del controller");
            a("Return every gamepad button to the console layout.", "Вернуть все кнопки геймпада как на консоли.",
              "Remettre tous les boutons de la manette comme sur la console.", "Alle Controller-Tasten auf die Konsolenbelegung zurücksetzen.",
              "Devolver todos los botones del mando a la distribución de la consola.",
              "Riporta tutti i pulsanti del controller alla disposizione della console.");
            a("Default gamepad layout restored", "Раскладка геймпада по умолчанию восстановлена", "Disposition de la manette rétablie",
              "Standard-Controllerbelegung wiederhergestellt", "Distribución del mando restablecida",
              "Disposizione del controller ripristinata");
            a("Player 1 name", "Имя игрока 1", "Nom du joueur 1", "Name von Spieler 1", "Nombre del jugador 1", "Nome giocatore 1");
            a("Player 2 name", "Имя игрока 2", "Nom du joueur 2", "Name von Spieler 2", "Nombre del jugador 2", "Nome giocatore 2");
            a("Player 1's gamertag (up to 15 characters), same as Network → Player name. Leave empty for a generated name.",
              "Ник игрока 1 (до 15 символов), как в разделе «Сеть → Имя игрока». Если поле пустое, ник подбирается автоматически.",
              "Gamertag du joueur 1 (15 caractères max.), le même que Réseau → Nom du joueur. Laissez vide pour générer un nom.",
              "Gamertag von Spieler 1 (bis 15 Zeichen), wie Netzwerk → Spielername. Ohne Eingabe wird ein Name erzeugt.",
              "Gamertag del jugador 1 (hasta 15 caracteres), el mismo que Red → Nombre del jugador. Déjalo vacío para generar un nombre.",
              "Gamertag del giocatore 1 (fino a 15 caratteri), lo stesso di Rete → Nome giocatore. Lascia vuoto per generare un nome.");
            a("Gamertag of player 2 (up to 15 characters); their own profile and settings. " +
              "Empty: player 1's name with (1) after it.",
              "Геймертег игрока 2 (до 15 символов); у него свой профиль и настройки. " +
              "Пусто — имя игрока 1 с (1) в конце.",
              "Gamertag du joueur 2 (15 caractères max.) ; son propre profil et ses réglages. " +
              "Vide : le nom du joueur 1 suivi de (1).",
              "Gamertag von Spieler 2 (bis 15 Zeichen); eigenes Profil und eigene Einstellungen. " +
              "Leer: der Name von Spieler 1 mit (1) dahinter.",
              "Gamertag del jugador 2 (hasta 15 caracteres); su propio perfil y ajustes. " +
              "Vacío: el nombre del jugador 1 con (1) detrás.",
              "Gamertag del giocatore 2 (fino a 15 caratteri); il suo profilo e le sue impostazioni. " +
              "Vuoto: il nome del giocatore 1 seguito da (1).");
            a("In the game: Campaign Mode → Splitscreen. A window opens: each player presses a button on their " +
              "device, and it is theirs. A key or the mouse gives the keyboard and mouse, a gamepad button that gamepad.",
              "В игре: «Кампания» → «Разделенный экран». Откроется окно: каждый игрок нажимает кнопку на своём " +
              "устройстве, и оно достаётся ему. Клавиша или мышь — клавиатура и мышь, кнопка геймпада — этот геймпад.",
              "Dans le jeu : Mode Campagne → Écran partagé. Une fenêtre s'ouvre : chaque joueur appuie sur un bouton de son " +
              "périphérique, qui devient le sien. Une touche ou la souris donne le clavier et la souris, un bouton de manette cette manette.",
              "Im Spiel: Kampagnenmodus → Splitscreen. Ein Fenster öffnet sich: Jeder Spieler drückt eine Taste auf seinem " +
              "Gerät, und es gehört ihm. Taste oder Maus: Tastatur und Maus, Controller-Taste: dieser Controller.",
              "En el juego: Modo Campaña → Pantalla dividida. Se abre una ventana: cada jugador pulsa un botón en su " +
              "dispositivo, y es suyo. Una tecla o el ratón dan el teclado y el ratón; un botón de mando, ese mando.",
              "Nel gioco: Modalità Campagna → Schermo condiviso. Si apre una finestra: ogni giocatore preme un tasto sul proprio " +
              "dispositivo, che diventa suo. Un tasto o il mouse danno tastiera e mouse, un tasto del controller quel controller.");

            // --- Network ---
            a("Name online", "Имя в сети", "Nom en ligne", "Online-Name", "Nombre en línea", "Nome online");
            a("OWN", "СВОЁ", "PERSO", "EIGENER", "PROPIO", "PROPRIO");
            a("STEAM: in the game and online you go by your Steam name. OWN: by the Player name below. " +
              "Without Steam running the Player name is used either way.",
              "STEAM: в игре и по сети у вас имя из Steam. СВОЁ: имя игрока ниже. Если Steam не запущен, " +
              "в любом случае используется имя игрока.",
              "STEAM : en jeu et en ligne, vous portez votre nom Steam. PERSO : le nom du joueur ci-dessous. " +
              "Sans Steam lancé, c'est toujours le nom du joueur.",
              "STEAM: Im Spiel und online heißt du wie bei Steam. EIGENER: der Spielername unten. " +
              "Läuft Steam nicht, gilt immer der Spielername.",
              "STEAM: en el juego y en línea usas tu nombre de Steam. PROPIO: el nombre del jugador de abajo. " +
              "Sin Steam en marcha se usa siempre el nombre del jugador.",
              "STEAM: nel gioco e online usi il tuo nome Steam. PROPRIO: il nome giocatore qui sotto. " +
              "Senza Steam avviato si usa sempre il nome giocatore.");
            a("Player name", "Имя игрока", "Nom du joueur", "Spielername", "Nombre del jugador", "Nome giocatore");
            a("The name your partner sees (up to 15 characters). Leave empty to use the computer's name.",
              "Имя, которое видит напарник (до 15 символов). Если пусто — имя компьютера.",
              "Le nom que voit votre partenaire (15 caractères max.). Vide : le nom de l'ordinateur.",
              "Der Name, den dein Partner sieht (bis zu 15 Zeichen). Leer: der Name des Computers.",
              "El nombre que ve tu compañero (hasta 15 caracteres). Vacío: el nombre del equipo.",
              "Il nome che vede il tuo compagno (fino a 15 caratteri). Vuoto: il nome del computer.");
            a("Host IP", "IP хоста", "IP de l'hôte", "Host-IP", "IP del anfitrión", "IP dell'host");
            // --- Network: the OpenPortroid server (Nicks.cs) ---
            a("Network", "Сеть", "Réseau", "Netzwerk", "Red", "Rete");
            a("LAN + Steam: the local network or a VPN (Radmin VPN, ZeroTier...), and Steam friends and lobbies " +
              "while Steam runs. OpenPortroid: play co-op online through the OpenPortroid server " +
              "(openportroid.com), no VPN, Steam or open ports. LAN: the local network or a VPN only. " +
              "Both players need the same choice.",
              "LAN + Steam: локальная сеть или VPN (Radmin VPN, ZeroTier...), а пока запущен Steam — ещё друзья и лобби Steam. " +
              "OpenPortroid: кооператив по интернету через сервер OpenPortroid (openportroid.com), без VPN, Steam и открытых портов. " +
              "LAN: только локальная сеть или VPN. У обоих игроков должно быть выбрано одно и то же.",
              "LAN + Steam : le réseau local ou un VPN (Radmin VPN, ZeroTier...), et les amis et salons Steam quand Steam est lancé. " +
              "OpenPortroid : coop en ligne via le serveur OpenPortroid (openportroid.com), sans VPN, Steam ni ports ouverts. " +
              "LAN : le réseau local ou un VPN seulement. Les deux joueurs doivent choisir la même chose.",
              "LAN + Steam: das lokale Netz oder ein VPN (Radmin VPN, ZeroTier...), dazu Steam-Freunde und -Lobbys, solange Steam läuft. " +
              "OpenPortroid: Online-Koop über den OpenPortroid-Server (openportroid.com), ohne VPN, Steam oder offene Ports. " +
              "LAN: nur das lokale Netz oder ein VPN. Beide Spieler brauchen dieselbe Wahl.",
              "LAN + Steam: la red local o una VPN (Radmin VPN, ZeroTier...), y amigos y salas de Steam mientras Steam está abierto. " +
              "OpenPortroid: cooperativo en línea a través del servidor OpenPortroid (openportroid.com), sin VPN, Steam ni puertos abiertos. " +
              "LAN: solo la red local o una VPN. Ambos jugadores deben elegir lo mismo.",
              "LAN + Steam: la rete locale o una VPN (Radmin VPN, ZeroTier...), più amici e lobby di Steam mentre Steam è aperto. " +
              "OpenPortroid: co-op online tramite il server OpenPortroid (openportroid.com), senza VPN, Steam o porte aperte. " +
              "LAN: solo la rete locale o una VPN. Entrambi i giocatori devono scegliere lo stesso.");
            a("The name your partner sees (up to 15 characters). Leave empty for a generated name. On the OpenPortroid " +
              "server only Latin letters, digits, _ and -, and it is yours alone: the first to take it keeps it " +
              "(it is freed after 180 days unused), and friends find you by it.",
              "Ник, который видит напарник (до 15 символов). Если поле пустое, ник подбирается автоматически. На сервере OpenPortroid — только латиница, " +
              "цифры, _ и -, и ник только твой: его оставляет за собой первый, кто занял (освобождается через 180 дней без игры), " +
              "и друзья находят тебя по нему.",
              "Le nom que voit ton partenaire (15 caractères max). Laisse vide pour générer un nom. Sur le serveur OpenPortroid, " +
              "seulement lettres latines, chiffres, _ et -, et il n'est qu'à toi : le premier qui le prend le garde " +
              "(libéré après 180 jours sans jouer), et tes amis te trouvent avec.",
              "Der Name, den dein Partner sieht (bis 15 Zeichen). Ohne Eingabe wird ein Name erzeugt. Auf dem OpenPortroid-Server " +
              "nur lateinische Buchstaben, Ziffern, _ und -, und er gehört nur dir: wer ihn zuerst nimmt, behält ihn " +
              "(frei nach 180 Tagen ohne Nutzung), und Freunde finden dich darüber.",
              "El nombre que ve tu compañero (hasta 15 caracteres). Déjalo vacío para generar un nombre. En el servidor OpenPortroid " +
              "solo letras latinas, cifras, _ y -, y es solo tuyo: quien lo toma primero se lo queda " +
              "(se libera tras 180 días sin uso), y tus amigos te encuentran por él.",
              "Il nome che vede il compagno (fino a 15 caratteri). Lascia vuoto per generare un nome. Sul server OpenPortroid " +
              "solo lettere latine, cifre, _ e -, ed è solo tuo: chi lo prende per primo lo tiene " +
              "(si libera dopo 180 giorni senza uso), e gli amici ti trovano con quello.");
            a("Player key", "Ключ игрока", "Clé du joueur", "Spielerschlüssel", "Clave del jugador", "Chiave del giocatore");
            a("COPY", "КОПИРОВАТЬ", "COPIER", "KOPIEREN", "COPIAR", "COPIA");
            a("Load a key", "Загрузить ключ", "Charger une clé", "Schlüssel laden", "Cargar una clave", "Carica una chiave");
            a("PASTE", "ВСТАВИТЬ", "COLLER", "EINFÜGEN", "PEGAR", "INCOLLA");
            a("Key copied. Keep it secret: it owns your name",
              "Ключ скопирован. Никому не давай: он владеет твоим ником",
              "Clé copiée. Garde-la secrète : elle possède ton nom",
              "Schlüssel kopiert. Halte ihn geheim: ihm gehört dein Name",
              "Clave copiada. Mantenla en secreto: es dueña de tu nombre",
              "Chiave copiata. Tienila segreta: possiede il tuo nome");
            a("Could not copy the key", "Не удалось скопировать ключ", "Impossible de copier la clé",
              "Schlüssel konnte nicht kopiert werden", "No se pudo copiar la clave", "Impossibile copiare la chiave");
            a("The key is your account on the OpenPortroid server, without a password: whoever has it owns your name. " +
              "Copy it to move your name to another PC or to keep it safe. Do not give it to anyone.",
              "Ключ — это твой аккаунт на сервере OpenPortroid, без пароля: у кого ключ, тому и принадлежит ник. " +
              "Скопируй его, чтобы перенести ник на другой ПК или сохранить на всякий случай. Никому не давай.",
              "La clé est ton compte sur le serveur OpenPortroid, sans mot de passe : qui l'a possède ton nom. " +
              "Copie-la pour emporter ton nom sur un autre PC ou la garder en sûreté. Ne la donne à personne.",
              "Der Schlüssel ist dein Konto auf dem OpenPortroid-Server, ohne Passwort: wer ihn hat, besitzt deinen Namen. " +
              "Kopiere ihn, um deinen Namen auf einen anderen PC mitzunehmen oder ihn aufzubewahren. Gib ihn niemandem.",
              "La clave es tu cuenta en el servidor OpenPortroid, sin contraseña: quien la tenga es dueño de tu nombre. " +
              "Cópiala para llevar tu nombre a otro PC o guardarla a salvo. No se la des a nadie.",
              "La chiave è il tuo account sul server OpenPortroid, senza password: chi la ha possiede il tuo nome. " +
              "Copiala per portare il nome su un altro PC o per conservarla. Non darla a nessuno.");
            a("The clipboard has no key (32 characters 0-9, a-f)",
              "В буфере обмена нет ключа (32 символа 0-9, a-f)",
              "Le presse-papiers ne contient pas de clé (32 caractères 0-9, a-f)",
              "Die Zwischenablage enthält keinen Schlüssel (32 Zeichen 0-9, a-f)",
              "El portapapeles no tiene una clave (32 caracteres 0-9, a-f)",
              "Gli appunti non contengono una chiave (32 caratteri 0-9, a-f)");
            a("This key is already in use", "Этот ключ уже используется", "Cette clé est déjà utilisée",
              "Dieser Schlüssel wird schon verwendet", "Esta clave ya está en uso", "Questa chiave è già in uso");
            a("Key loaded: your name is now the one claimed with it",
              "Ключ загружен: теперь твой ник — тот, что занят с этим ключом",
              "Clé chargée : ton nom est désormais celui pris avec elle",
              "Schlüssel geladen: dein Name ist jetzt der damit belegte",
              "Clave cargada: tu nombre es ahora el reservado con ella",
              "Chiave caricata: il tuo nome è ora quello preso con essa");
            a("Takes a key copied on another PC from the clipboard: your name comes with it. " +
              "The current key is replaced - copy it first if its name matters.",
              "Берёт из буфера обмена ключ, скопированный на другом ПК, вместе с ним приходит твой ник. " +
              "Текущий ключ заменится — сначала скопируй его, если его ник тебе нужен.",
              "Prend dans le presse-papiers une clé copiée sur un autre PC : ton nom vient avec. " +
              "La clé actuelle est remplacée - copie-la d'abord si son nom compte.",
              "Übernimmt einen auf einem anderen PC kopierten Schlüssel aus der Zwischenablage: dein Name kommt mit. " +
              "Der aktuelle Schlüssel wird ersetzt - kopiere ihn zuerst, wenn sein Name dir wichtig ist.",
              "Toma del portapapeles una clave copiada en otro PC: tu nombre viene con ella. " +
              "La clave actual se reemplaza: cópiala antes si su nombre te importa.",
              "Prende dagli appunti una chiave copiata su un altro PC: il tuo nome arriva con essa. " +
              "La chiave attuale viene sostituita: copiala prima se il suo nome ti interessa.");
            a("The name {0} is yours.", "Ник {0} твой.", "Le nom {0} est à toi.", "Der Name {0} gehört dir.", "El nombre {0} es tuyo.", "Il nome {0} è tuo.");
            a("The name {0} is free: it becomes yours when you press Play.",
              "Ник {0} свободен: станет твоим, когда нажмёшь «Играть».",
              "Le nom {0} est libre : il sera à toi quand tu appuieras sur Jouer.",
              "Der Name {0} ist frei: er gehört dir, sobald du Spielen drückst.",
              "El nombre {0} está libre: será tuyo al pulsar Jugar.",
              "Il nome {0} è libero: diventa tuo quando premi Gioca.");
            a("The name {0} is taken by another player: choose another.",
              "Ник {0} занят другим игроком: выбери другой.",
              "Le nom {0} est pris par un autre joueur : choisis-en un autre.",
              "Der Name {0} ist von einem anderen Spieler belegt: wähle einen anderen.",
              "El nombre {0} lo usa otro jugador: elige otro.",
              "Il nome {0} è di un altro giocatore: scegline un altro.");
            a("Only Latin letters, digits, _ and - (up to 15).",
              "Только латиница, цифры, _ и - (до 15).",
              "Seulement lettres latines, chiffres, _ et - (15 max.).",
              "Nur lateinische Buchstaben, Ziffern, _ und - (bis 15).",
              "Solo letras latinas, dígitos, _ y - (hasta 15).",
              "Solo lettere latine, cifre, _ e - (fino a 15).");
            a("Checking the name {0}…", "Проверка ника {0}…", "Vérification du nom {0}…", "Name {0} wird geprüft…",
              "Comprobando el nombre {0}…", "Verifica del nome {0}…");
            a("The OpenPortroid server does not answer: the name could not be checked.",
              "Сервер OpenPortroid не отвечает: ник не проверить.",
              "Le serveur OpenPortroid ne répond pas : le nom n'a pas pu être vérifié.",
              "Der OpenPortroid-Server antwortet nicht: der Name konnte nicht geprüft werden.",
              "El servidor OpenPortroid no responde: no se pudo comprobar el nombre.",
              "Il server OpenPortroid non risponde: impossibile verificare il nome.");
            a("CHECKING THE NAME…", "ПРОВЕРКА НИКА…", "VÉRIFICATION DU NOM…", "NAME WIRD GEPRÜFT…", "COMPROBANDO EL NOMBRE…", "VERIFICA DEL NOME…");
            a("The name {0} is taken: choose another in Settings → Network",
              "Ник {0} занят: выбери другой в Настройки → Сеть",
              "Le nom {0} est pris : choisis-en un autre dans Paramètres → Réseau",
              "Der Name {0} ist belegt: wähle einen anderen unter Einstellungen → Netzwerk",
              "El nombre {0} está ocupado: elige otro en Ajustes → Red",
              "Il nome {0} è occupato: scegline un altro in Impostazioni → Rete");
            a("Leave empty: the host is found automatically on the local network or Radmin VPN. " +
              "Enter an address only if the host is not found, for example over the internet.",
              "Оставьте пустым — хост найдётся сам в локальной сети или Radmin VPN. Вводите адрес, только если хост " +
              "не находится, например через интернет.",
              "Laissez vide : l'hôte est trouvé automatiquement sur le réseau local ou Radmin VPN. Saisissez une " +
              "adresse seulement si l'hôte n'est pas trouvé, par exemple via Internet.",
              "Leer lassen: Der Host wird im lokalen Netz oder in Radmin VPN automatisch gefunden. Eine Adresse nur " +
              "eingeben, wenn der Host nicht gefunden wird, etwa über das Internet.",
              "Déjalo vacío: el anfitrión se encuentra solo en la red local o en Radmin VPN. Escribe una dirección " +
              "solo si no se encuentra, por ejemplo por internet.",
              "Lascia vuoto: l'host viene trovato da solo nella rete locale o in Radmin VPN. Inserisci un indirizzo " +
              "solo se l'host non viene trovato, ad esempio via internet.");
            a("Input delay margin", "Запас задержки ввода", "Marge de latence", "Eingabepuffer", "Margen de retardo",
              "Margine di ritardo");
            a("Added to the network delay. 0 is the minimum. If the game stutters waiting for the partner on an unstable " +
              "connection, set 16-50. Must be the same for both players.",
              "Добавляется к сетевой задержке. 0 — минимум. Если на нестабильном соединении игра подтормаживает в " +
              "ожидании напарника, поставьте 16-50. Должен совпадать у обоих игроков.",
              "S'ajoute à la latence réseau. 0 est le minimum. Si le jeu saccade en attendant le partenaire sur une " +
              "connexion instable, mettez 16-50. Doit être identique chez les deux joueurs.",
              "Wird zur Netzwerkverzögerung addiert. 0 ist das Minimum. Wenn das Spiel bei instabiler Verbindung beim " +
              "Warten auf den Partner ruckelt, 16-50 einstellen. Muss bei beiden Spielern gleich sein.",
              "Se suma al retardo de red. 0 es el mínimo. Si el juego da tirones esperando al compañero con una " +
              "conexión inestable, pon 16-50. Debe ser igual para los dos jugadores.",
              "Si aggiunge al ritardo di rete. 0 è il minimo. Se il gioco scatta aspettando il compagno su una " +
              "connessione instabile, imposta 16-50. Deve essere uguale per entrambi i giocatori.");
            a("Windows Firewall", "Брандмауэр Windows", "Pare-feu Windows", "Windows-Firewall", "Firewall de Windows",
              "Firewall di Windows");
            a("ALLOW", "РАЗРЕШИТЬ", "AUTORISER", "ZULASSEN", "PERMITIR", "CONSENTI");
            a("Allow incoming connections to the game on every network type (Windows treats Radmin as public). " +
              "Needs administrator rights: Windows will ask to confirm. Done once on both PCs.",
              "Разрешить входящие подключения к игре во всех типах сетей (Radmin Windows считает общественной). " +
              "Нужны права администратора — Windows попросит подтвердить. Делается один раз на обоих ПК.",
              "Autoriser les connexions entrantes vers le jeu sur tous les types de réseau (Windows considère Radmin " +
              "comme public). Nécessite les droits d'administrateur : Windows demandera une confirmation. À faire une " +
              "fois sur les deux PC.",
              "Eingehende Verbindungen zum Spiel in allen Netzwerktypen zulassen (Windows behandelt Radmin als " +
              "öffentlich). Benötigt Administratorrechte: Windows fragt nach. Einmal auf beiden PCs.",
              "Permitir conexiones entrantes al juego en todos los tipos de red (Windows trata Radmin como pública). " +
              "Requiere permisos de administrador: Windows pedirá confirmación. Se hace una vez en ambos PC.",
              "Consenti le connessioni in entrata al gioco su ogni tipo di rete (Windows considera Radmin pubblica). " +
              "Servono i diritti di amministratore: Windows chiederà conferma. Va fatto una volta su entrambi i PC.");
            a("Co-op log", "Лог кооператива", "Journal coop", "Koop-Protokoll", "Registro cooperativo", "Registro cooperativa");
            a("Writes logs/net/coop_debug.log to the game folder to help investigate desyncs. Costs a little performance.",
              "Записывает logs/net/coop_debug.log в папку игры для разбора рассинхронов. Немного снижает производительность.",
              "Écrit logs/net/coop_debug.log dans le dossier du jeu, utile pour analyser les désynchronisations. Coûte un peu " +
              "de performances.",
              "Schreibt logs/net/coop_debug.log in den Spielordner, nötig zur Untersuchung von Desyncs. Kostet etwas Leistung.",
              "Escribe logs/net/coop_debug.log en la carpeta del juego; sirve para investigar desincronizaciones. Cuesta algo " +
              "de rendimiento.",
              "Scrive logs/net/coop_debug.log nella cartella del gioco, utile per analizzare le desincronizzazioni. Costa un " +
              "po' di prestazioni.");
            // The menu names as the game shows them in each language.
            a("The role is chosen automatically: on Play the launcher looks for a host on the local network. If one is " +
              "found you join it, otherwise you become the host. The second player presses Play a few seconds after " +
              "the first player's game has started. Then both, in the game: Campaign Mode → Search Co-op Game.",
              "Роль выбирается сама: по кнопке «Играть» лаунчер ищет хост в локальной сети. Если находит, вы " +
              "подключаетесь к нему, иначе становитесь хостом. Второй игрок жмёт «Играть» через несколько секунд " +
              "после того, как запустилась игра первого. Затем оба в игре: Кампания → Найти игру.",
              "Le rôle est choisi automatiquement : avec Jouer, le lanceur cherche un hôte sur le réseau local. S'il " +
              "en trouve un, vous le rejoignez, sinon vous devenez l'hôte. Le second joueur appuie sur Jouer quelques " +
              "secondes après le lancement du jeu du premier. Puis tous les deux, dans le jeu : Mode campagne → " +
              "Chercher partie coop.",
              "Die Rolle wird automatisch gewählt: Bei Spielen sucht der Launcher einen Host im lokalen Netz. Wird " +
              "einer gefunden, trittst du bei, sonst wirst du Host. Der zweite Spieler drückt Spielen ein paar " +
              "Sekunden nach dem Start des Spiels des ersten. Dann beide im Spiel: Kampagnenmodus → Coop-Spiel suchen.",
              "El papel se elige solo: al pulsar Jugar, el lanzador busca un anfitrión en la red local. Si lo " +
              "encuentra, te unes; si no, eres el anfitrión. El segundo jugador pulsa Jugar unos segundos después de " +
              "que se inicie el juego del primero. Luego ambos, en el juego: Modo campaña → Buscar partida coop.",
              "Il ruolo si sceglie da solo: con Gioca il launcher cerca un host nella rete locale. Se lo trova ti " +
              "unisci, altrimenti diventi l'host. Il secondo giocatore preme Gioca qualche secondo dopo l'avvio del " +
              "gioco del primo. Poi entrambi, nel gioco: Modalità campagna → Cerca partita co-op.");

            // --- Advanced ---
            a("God mode (cheat)", "Бессмертие (чит)", "Mode dieu (triche)", "Gottmodus (Cheat)", "Modo dios (truco)",
              "Modalità dio (trucco)");
            a("The player takes no damage. Has no effect in online co-op.",
              "Игрок не получает урона. В сетевом кооперативе не действует.",
              "Le joueur ne subit aucun dégât. Sans effet en coop en ligne.",
              "Der Spieler erleidet keinen Schaden. Wirkt nicht im Online-Koop.",
              "El jugador no recibe daño. No funciona en el cooperativo en línea.",
              "Il giocatore non subisce danni. Non ha effetto nella cooperativa online.");
            a("Close the launcher", "Закрывать лаунчер", "Fermer le lanceur", "Launcher schließen", "Cerrar el lanzador",
              "Chiudi il launcher");
            a("Close this window once the game has started.", "Закрывать это окно после запуска игры.",
              "Fermer cette fenêtre une fois le jeu lancé.", "Dieses Fenster nach dem Spielstart schließen.",
              "Cerrar esta ventana cuando el juego se haya iniciado.", "Chiudi questa finestra dopo l'avvio del gioco.");
            a("Extra arguments", "Доп. аргументы", "Arguments en plus", "Zusätzliche Argumente", "Argumentos extra",
              "Argomenti extra");
            a("Extra command-line arguments appended to the game's launch (for advanced users).",
              "Дополнительные аргументы командной строки игры, добавляются в конец (для опытных).",
              "Arguments de ligne de commande supplémentaires pour le jeu, ajoutés à la fin (utilisateurs avancés).",
              "Zusätzliche Kommandozeilenargumente für das Spiel, am Ende angehängt (für Fortgeschrittene).",
              "Argumentos de línea de comandos adicionales para el juego, añadidos al final (usuarios avanzados).",
              "Argomenti aggiuntivi della riga di comando per il gioco, aggiunti alla fine (utenti esperti).");
            a("Game folder", "Папка игры", "Dossier du jeu", "Spielordner", "Carpeta del juego", "Cartella del gioco");
            a("OPEN", "ОТКРЫТЬ", "OUVRIR", "ÖFFNEN", "ABRIR", "APRI");
            a("Game not found", "Игра не найдена", "Jeu introuvable", "Spiel nicht gefunden", "Juego no encontrado",
              "Gioco non trovato");
            a("Open the game folder in Explorer (logs, settings, shader cache).",
              "Открыть папку игры в проводнике (логи, настройки, кэш шейдеров).",
              "Ouvrir le dossier du jeu dans l'Explorateur (journaux, paramètres, cache de shaders).",
              "Den Spielordner im Explorer öffnen (Logs, Einstellungen, Shader-Cache).",
              "Abrir la carpeta del juego en el Explorador (registros, ajustes, caché de shaders).",
              "Apri la cartella del gioco in Esplora file (log, impostazioni, cache degli shader).");
            a("Saves", "Сохранения", "Sauvegardes", "Spielstände", "Partidas guardadas", "Salvataggi");
            a("No saves yet: {0}", "Сохранений пока нет: {0}", "Pas encore de sauvegardes : {0}", "Noch keine Spielstände: {0}",
              "Aún no hay partidas guardadas: {0}", "Ancora nessun salvataggio: {0}");
            a("Opens the current profile's save folder (for the main profile: Documents\\armyoftworecomp_tu2).",
              "Открыть папку сохранений текущего профиля (у основного: Documents\\armyoftworecomp_tu2).",
              "Le dossier des sauvegardes du profil actuel (celui du profil principal : Documents\\armyoftworecomp_tu2).",
              "Der Ordner mit den Spielständen des aktuellen Profils (beim Hauptprofil: Documents\\armyoftworecomp_tu2).",
              "La carpeta de partidas del perfil actual (la del perfil principal: Documents\\armyoftworecomp_tu2).",
              "La cartella dei salvataggi del profilo attuale (quella del profilo principale: Documents\\armyoftworecomp_tu2).");
            a("Game files and DLC", "Файлы игры и DLC", "Fichiers du jeu et DLC", "Spieldateien und DLC",
              "Archivos del juego y DLC", "File del gioco e DLC");
            a("Install the game from your own disc image and Title Update 2, or add downloadable content (DLC).",
              "Установить игру со своего образа диска и Title Update 2 или добавить загружаемый контент (DLC).",
              "Installer le jeu depuis votre propre image disque et le Title Update 2, ou ajouter du contenu " +
              "téléchargeable (DLC).",
              "Das Spiel aus deinem eigenen Disc-Image und Title Update 2 installieren oder Zusatzinhalte (DLC) hinzufügen.",
              "Instalar el juego desde tu propia imagen de disco y el Title Update 2, o añadir contenido descargable (DLC).",
              "Installa il gioco dalla tua immagine disco e dal Title Update 2, o aggiungi contenuti scaricabili (DLC).");
            a("Desktop shortcut", "Ярлык на рабочем столе", "Raccourci sur le bureau", "Desktop-Verknüpfung",
              "Acceso directo", "Collegamento sul desktop");
            a("CREATE", "СОЗДАТЬ", "CRÉER", "ERSTELLEN", "CREAR", "CREA");
            a("Shortcut created on the desktop", "Ярлык создан на рабочем столе", "Raccourci créé sur le bureau",
              "Verknüpfung auf dem Desktop erstellt", "Acceso directo creado en el escritorio", "Collegamento creato sul desktop");
            a("Could not create the shortcut", "Не удалось создать ярлык", "Impossible de créer le raccourci",
              "Verknüpfung konnte nicht erstellt werden", "No se pudo crear el acceso directo", "Impossibile creare il collegamento");
            a("Create an \"Army of Two\" shortcut on the desktop that starts this launcher.",
              "Создать на рабочем столе ярлык «Army of Two», запускающий этот лаунчер.",
              "Créer sur le bureau un raccourci « Army of Two » qui lance ce lanceur.",
              "Eine Verknüpfung „Army of Two“ auf dem Desktop erstellen, die diesen Launcher startet.",
              "Crear en el escritorio un acceso directo «Army of Two» que abre este lanzador.",
              "Crea sul desktop un collegamento «Army of Two» che avvia questo launcher.");
            a("Install folder", "Папка установки", "Dossier d'installation", "Installationsordner",
              "Carpeta de instalación", "Cartella di installazione");
            a("the game's folder", "папка игры", "le dossier du jeu", "der Ordner des Spiels", "la carpeta del juego",
              "la cartella del gioco");
            a("{0} free", "свободно {0}", "{0} libres", "{0} frei", "{0} libres", "{0} liberi");
            a("Folder for the game files (about 5.5 GB)", "Папка для файлов игры (около 5,5 ГБ)",
              "Dossier des fichiers du jeu (environ 5,5 Go)", "Ordner für die Spieldateien (etwa 5,5 GB)",
              "Carpeta para los archivos del juego (unos 5,5 GB)", "Cartella per i file del gioco (circa 5,5 GB)");
            a("Where the game files are copied: the game's folder, or another one with enough space (another drive, " +
              "the SD card on a Steam Deck). Files installed earlier stay where they are.",
              "Куда копируются файлы игры: в папку игры или в другую, где хватает места (другой диск, " +
              "SD-карта на Steam Deck). Уже установленные файлы остаются на месте.",
              "Où copier les fichiers du jeu : le dossier du jeu, ou un autre avec assez de place (un autre disque, " +
              "la carte SD d'un Steam Deck). Les fichiers déjà installés restent où ils sont.",
              "Wohin die Spieldateien kopiert werden: in den Ordner des Spiels oder einen anderen mit genug Platz " +
              "(ein anderes Laufwerk, die SD-Karte eines Steam Deck). Bereits installierte Dateien bleiben, wo sie sind.",
              "Dónde se copian los archivos del juego: la carpeta del juego u otra con espacio suficiente (otro disco, " +
              "la tarjeta SD de una Steam Deck). Los archivos ya instalados se quedan donde están.",
              "Dove vengono copiati i file del gioco: la cartella del gioco o un'altra con spazio sufficiente (un altro " +
              "disco, la scheda SD di uno Steam Deck). I file già installati restano dove sono.");
            a("Game path", "Путь к игре", "Chemin du jeu", "Spielpfad", "Ruta del juego", "Percorso del gioco");
            a("CHANGE", "ИЗМЕНИТЬ", "CHANGER", "ÄNDERN", "CAMBIAR", "CAMBIA");
            a("Locate armyoftworecomp.exe manually if the launcher is not in the game folder.",
              "Указать armyoftworecomp.exe вручную, если лаунчер лежит не в папке игры.",
              "Indiquer armyoftworecomp.exe manuellement si le lanceur n'est pas dans le dossier du jeu.",
              "armyoftworecomp.exe von Hand wählen, wenn der Launcher nicht im Spielordner liegt.",
              "Indicar armyoftworecomp.exe a mano si el lanzador no está en la carpeta del juego.",
              "Indica armyoftworecomp.exe a mano se il launcher non è nella cartella del gioco.");
            a("Launcher settings", "Настройки лаунчера", "Paramètres du lanceur", "Launcher-Einstellungen",
              "Ajustes del lanzador", "Impostazioni launcher");
            a("RESET", "СБРОСИТЬ", "RÉINITIALISER", "ZURÜCKSETZEN", "RESTABLECER", "RIPRISTINA");
            a("Settings reset to defaults", "Настройки сброшены", "Paramètres réinitialisés", "Einstellungen zurückgesetzt",
              "Ajustes restablecidos", "Impostazioni ripristinate");
            a("Return every launcher setting to its default. Game files are not changed.",
              "Вернуть все настройки лаунчера к значениям по умолчанию. Файлы игры не меняются.",
              "Remettre tous les paramètres du lanceur par défaut. Les fichiers du jeu ne sont pas modifiés.",
              "Alle Launcher-Einstellungen auf Standard zurücksetzen. Die Spieldateien bleiben unverändert.",
              "Devolver todos los ajustes del lanzador a sus valores predeterminados. Los archivos del juego no cambian.",
              "Riporta ogni impostazione del launcher al valore predefinito. I file del gioco non cambiano.");

            // --- Messages ---
            a("Where is armyoftworecomp.exe?", "Где armyoftworecomp.exe?", "Où se trouve armyoftworecomp.exe ?",
              "Wo ist armyoftworecomp.exe?", "¿Dónde está armyoftworecomp.exe?", "Dov'è armyoftworecomp.exe?");
            a("Programs", "Программы", "Programmes", "Programme", "Programas", "Programmi");
            a("Set the game path first", "Сначала укажите путь к игре", "Indiquez d'abord le chemin du jeu",
              "Zuerst den Spielpfad festlegen", "Primero indica la ruta del juego", "Prima indica il percorso del gioco");
            a("Done: incoming connections to the game are allowed", "Готово: входящие подключения к игре разрешены",
              "Terminé : les connexions entrantes vers le jeu sont autorisées",
              "Fertig: Eingehende Verbindungen zum Spiel sind zugelassen",
              "Hecho: se permiten las conexiones entrantes al juego",
              "Fatto: le connessioni in entrata al gioco sono consentite");
            a("Failed: the administrator prompt must be confirmed", "Не удалось: нужно подтвердить запрос администратора",
              "Échec (la demande d'administrateur doit être confirmée)",
              "Fehlgeschlagen (die Administratorabfrage muss bestätigt werden)",
              "Error (hay que confirmar la solicitud de administrador)",
              "Non riuscito (bisogna confermare la richiesta di amministratore)");
            a("The game is already running", "Игра уже запущена", "Le jeu est déjà lancé", "Das Spiel läuft bereits",
              "El juego ya está en marcha", "Il gioco è già in esecuzione");
            a("Could not start the game: {0}", "Не удалось запустить игру: {0}", "Impossible de lancer le jeu : {0}",
              "Spiel konnte nicht gestartet werden: {0}", "No se pudo iniciar el juego: {0}", "Impossibile avviare il gioco: {0}");
            a("Host found: {0} - joining", "Хост найден: {0} — подключаемся", "Hôte trouvé : {0} - connexion",
              "Host gefunden: {0} - verbinde", "Anfitrión encontrado: {0} - uniéndose", "Host trovato: {0} - connessione");
            a("No host found - hosting a game", "Хост не найден — создаём игру", "Aucun hôte trouvé - vous hébergez la partie",
              "Kein Host gefunden - du hostest das Spiel", "Ningún anfitrión - creas la partida", "Nessun host trovato - ospiti la partita");

            // --- Installation ---
            a("GAME INSTALLATION", "УСТАНОВКА ИГРЫ", "INSTALLATION DU JEU", "SPIELINSTALLATION", "INSTALACIÓN DEL JUEGO",
              "INSTALLAZIONE DEL GIOCO");
            a("The launcher contains no game files: you need your own copy of Army of Two for Xbox 360 and " +
              "Title Update 2. Choose the files below or drop them on this window.",
              "В лаунчере нет файлов игры: нужна ваша собственная копия Army of Two для Xbox 360 и Title Update 2. " +
              "Выберите файлы ниже или перетащите их в это окно.",
              "Le lanceur ne contient aucun fichier du jeu : il vous faut votre propre exemplaire d'Army of Two pour " +
              "Xbox 360 et le Title Update 2. Choisissez les fichiers ci-dessous ou déposez-les sur cette fenêtre.",
              "Der Launcher enthält keine Spieldateien: Du brauchst deine eigene Kopie von Army of Two für Xbox 360 " +
              "und Title Update 2. Wähle die Dateien unten oder ziehe sie auf dieses Fenster.",
              "El lanzador no incluye archivos del juego: necesitas tu propia copia de Army of Two para Xbox 360 y el " +
              "Title Update 2. Elige los archivos abajo o arrástralos a esta ventana.",
              "Il launcher non contiene file del gioco: serve la tua copia di Army of Two per Xbox 360 e il Title " +
              "Update 2. Scegli i file qui sotto o trascinali su questa finestra.");
            a("Game", "Игра", "Jeu", "Spiel", "Juego", "Gioco");
            a("game", "игра", "jeu", "Spiel", "juego", "gioco");
            a("installed", "установлено", "installé", "installiert", "instalado", "installato");
            a("not chosen - a disc image (.iso) or the game folder", "не выбрано — образ диска (.iso) или папка игры",
              "non choisi - une image disque (.iso) ou le dossier du jeu",
              "nicht gewählt - ein Disc-Image (.iso) oder der Spielordner",
              "sin elegir - una imagen de disco (.iso) o la carpeta del juego",
              "non scelto - un'immagine disco (.iso) o la cartella del gioco");
            a("not chosen - required", "не выбрано — обязательно", "non choisi - obligatoire", "nicht gewählt - erforderlich",
              "sin elegir - obligatorio", "non scelto - obbligatorio");
            a("Downloadable content (DLC)", "Загружаемый контент (DLC)", "Contenu téléchargeable (DLC)", "Zusatzinhalte (DLC)",
              "Contenido descargable (DLC)", "Contenuti scaricabili (DLC)");
            a("packages installed: {0}", "установлено пакетов: {0}", "paquets installés : {0}", "installierte Pakete: {0}",
              "paquetes instalados: {0}", "pacchetti installati: {0}");
            a("none chosen - can be added later", "не выбрано — можно добавить позже", "aucun choisi - ajoutable plus tard",
              "nichts gewählt - später möglich", "nada elegido - se puede añadir después", "nessuno scelto - si può aggiungere dopo");
            a("created after installation", "создаётся после установки", "créé après l'installation",
              "wird nach der Installation erstellt", "se crea tras la instalación", "creato dopo l'installazione");
            a("CHOOSE", "ВЫБРАТЬ", "CHOISIR", "WÄHLEN", "ELEGIR", "SCEGLI");
            a("ADD", "ДОБАВИТЬ", "AJOUTER", "HINZUFÜGEN", "AÑADIR", "AGGIUNGI");
            a("CANCELLING…", "ОТМЕНА…", "ANNULATION…", "ABBRUCH…", "CANCELANDO…", "ANNULLAMENTO…");
            a("CANCEL", "ОТМЕНИТЬ", "ANNULER", "ABBRECHEN", "CANCELAR", "ANNULLA");
            a("EVERYTHING IS INSTALLED", "ВСЁ УСТАНОВЛЕНО", "TOUT EST INSTALLÉ", "ALLES INSTALLIERT", "TODO INSTALADO",
              "TUTTO INSTALLATO");
            a("Added: {0}", "Добавлено: {0}", "Ajouté : {0}", "Hinzugefügt: {0}", "Añadido: {0}", "Aggiunto: {0}");
            a("Army of Two game image (Xbox 360)", "Образ игры Army of Two (Xbox 360)", "Image du jeu Army of Two (Xbox 360)",
              "Spiel-Image von Army of Two (Xbox 360)", "Imagen del juego Army of Two (Xbox 360)",
              "Immagine del gioco Army of Two (Xbox 360)");
            a("Disc image", "Образ диска", "Image disque", "Disc-Image", "Imagen de disco", "Immagine disco");
            a("Extracted game", "Распакованная игра", "Jeu extrait", "Entpacktes Spiel", "Juego extraído", "Gioco estratto");
            a("All files", "Все файлы", "Tous les fichiers", "Alle Dateien", "Todos los archivos", "Tutti i file");
            a("DLC packages", "Пакеты DLC", "Paquets DLC", "DLC-Pakete", "Paquetes DLC", "Pacchetti DLC");
            a("Preparing", "Подготовка", "Préparation", "Vorbereitung", "Preparando", "Preparazione");
            a("Installation cancelled", "Установка отменена", "Installation annulée", "Installation abgebrochen",
              "Instalación cancelada", "Installazione annullata");
            a("Game installed, shortcut created on the desktop", "Игра установлена, ярлык создан на рабочем столе",
              "Jeu installé, raccourci créé sur le bureau", "Spiel installiert, Verknüpfung auf dem Desktop erstellt",
              "Juego instalado, acceso directo creado en el escritorio", "Gioco installato, collegamento creato sul desktop");
            a("Installation complete", "Установка завершена", "Installation terminée", "Installation abgeschlossen",
              "Instalación completada", "Installazione completata");
            a("Choose your Europe or USA disc image (.iso), Games on Demand package, or default.xex from the extracted game.",
              "Выберите европейский или американский образ диска (.iso), пакет Games on Demand или default.xex распакованной игры.",
              "Sélectionnez une image disque (.iso) européenne ou américaine, un paquet Games on Demand ou le default.xex du jeu extrait.",
              "Wähle ein europäisches oder US-amerikanisches Disc-Image (.iso), ein Games-on-Demand-Paket oder die default.xex des entpackten Spiels.",
              "Selecciona una imagen de disco (.iso) de Europa o EE. UU., un paquete Games on Demand o el default.xex del juego extraído.",
              "Seleziona un'immagine disco (.iso) europea o statunitense, un pacchetto Games on Demand o il default.xex del gioco estratto.");
            a("Choose the Title Update 2 for your disc (Europe: TU_12K222C_…; USA: TU_12K21VO_…).",
              "Выберите Title Update 2 для вашего диска (Европа — TU_12K222C_…, США — TU_12K21VO_…).",
              "Sélectionnez le Title Update 2 de votre disque (Europe : TU_12K222C_…, États-Unis : TU_12K21VO_…).",
              "Wähle das Title Update 2 für deine Disc (Europa: TU_12K222C_…, USA: TU_12K21VO_…).",
              "Selecciona el Title Update 2 de tu disco (Europa: TU_12K222C_…, EE. UU.: TU_12K21VO_…).",
              "Seleziona il Title Update 2 del tuo disco (Europa: TU_12K222C_…, USA: TU_12K21VO_…).");
            a("Optional: the Veteran Map Pack and SSC Challenge: Versus Mode Pack 1 packages (on the console: " +
              "Content\\0000000000000000\\454107F8\\00000002). Can be added later. In co-op both players need the same content.",
              "Необязательно: пакеты Veteran Map Pack и SSC Challenge: Versus Mode Pack 1 (на консоли: " +
              "Content\\0000000000000000\\454107F8\\00000002). Можно добавить позже. В кооперативе у обоих игроков " +
              "должен быть одинаковый контент.",
              "Facultatif : les paquets Veteran Map Pack et SSC Challenge: Versus Mode Pack 1 (sur la console : " +
              "Content\\0000000000000000\\454107F8\\00000002). Ajoutables plus tard. En coop, les deux joueurs doivent " +
              "avoir le même contenu.",
              "Optional: die Pakete Veteran Map Pack und SSC Challenge: Versus Mode Pack 1 (auf der Konsole: " +
              "Content\\0000000000000000\\454107F8\\00000002). Kann später hinzugefügt werden. Im Koop brauchen beide " +
              "Spieler dieselben Inhalte.",
              "Opcional: los paquetes Veteran Map Pack y SSC Challenge: Versus Mode Pack 1 (en la consola: " +
              "Content\\0000000000000000\\454107F8\\00000002). Se pueden añadir más tarde. En cooperativo ambos " +
              "jugadores necesitan el mismo contenido.",
              "Facoltativo: i pacchetti Veteran Map Pack e SSC Challenge: Versus Mode Pack 1 (sulla console: " +
              "Content\\0000000000000000\\454107F8\\00000002). Si possono aggiungere dopo. In cooperativa entrambi i " +
              "giocatori devono avere gli stessi contenuti.");
            a("Copy the selected files. After that, the game runs without the disc image.",
              "Скопировать выбранные файлы. После этого игра работает без образа.",
              "Copier les fichiers choisis. Ensuite, le jeu fonctionne sans l'image.",
              "Die gewählten Dateien kopieren. Danach läuft das Spiel ohne das Image.",
              "Copiar los archivos elegidos. Después el juego funciona sin la imagen.",
              "Copia i file scelti. Dopo il gioco funziona senza l'immagine.");
            a("Checking the game version", "Проверка версии игры", "Vérification de la version du jeu", "Prüfe die Spielversion",
              "Comprobando la versión del juego", "Verifica della versione del gioco");
            a("Copying the game files", "Копирование файлов игры", "Copie des fichiers du jeu", "Kopiere Spieldateien",
              "Copiando los archivos del juego", "Copia dei file del gioco");
            a("Extracting the game", "Распаковка игры", "Extraction du jeu", "Entpacke das Spiel", "Extrayendo el juego",
              "Estrazione del gioco");

            // --- Installation errors ---
            a("{0} is missing from the game folder", "{0} нет в папке игры", "{0} est absent du dossier du jeu",
              "{0} fehlt im Spielordner", "Falta {0} en la carpeta del juego", "{0} manca nella cartella del gioco");
            a("the processor is too old: SSE4.2 is required (1st-gen Intel Core i / AMD FX or newer)",
              "процессор слишком старый: нужен SSE4.2 (Intel Core i первого поколения / AMD FX и новее)",
              "processeur trop ancien : SSE4.2 requis (Intel Core i 1re génération / AMD FX ou plus récent)",
              "Prozessor zu alt: SSE4.2 erforderlich (Intel Core i 1. Generation / AMD FX oder neuer)",
              "procesador demasiado antiguo: se requiere SSE4.2 (Intel Core i 1.ª generación / AMD FX o posterior)",
              "processore troppo vecchio: serve SSE4.2 (Intel Core i 1ª generazione / AMD FX o successivi)");
            a("not an Xbox 360 disc image or a TU / DLC package", "это не образ диска Xbox 360 и не пакет TU / DLC",
              "ce n'est ni une image disque Xbox 360 ni un paquet TU / DLC", "kein Xbox-360-Disc-Image und kein TU-/DLC-Paket",
              "no es una imagen de disco de Xbox 360 ni un paquete TU / DLC",
              "non è un'immagine disco Xbox 360 né un pacchetto TU / DLC");
            a("the disc image is damaged", "образ диска повреждён", "l'image disque est endommagée", "das Disc-Image ist beschädigt",
              "la imagen de disco está dañada", "l'immagine disco è danneggiata");
            a("the package is damaged", "пакет повреждён", "le paquet est endommagé", "das Paket ist beschädigt",
              "el paquete está dañado", "il pacchetto è danneggiato");
            a("file not found", "файл не найден", "fichier introuvable", "Datei nicht gefunden", "archivo no encontrado",
              "file non trovato");
            a("This folder does not contain an extracted game (default.xex and AO2Game)",
              "В этой папке нет распакованной игры (default.xex и AO2Game)",
              "Ce dossier ne contient pas de jeu extrait (default.xex et AO2Game)",
              "Dieser Ordner enthält kein entpacktes Spiel (default.xex und AO2Game)",
              "Esta carpeta no tiene el juego extraído (default.xex y AO2Game)",
              "Questa cartella non contiene il gioco estratto (default.xex e AO2Game)");
            a("{0}: no game on this disc (default.xex)", "{0}: на этом диске нет игры (default.xex)",
              "{0} : aucun jeu sur ce disque (default.xex)", "{0}: kein Spiel auf dieser Disc (default.xex)",
              "{0}: no hay juego en este disco (default.xex)", "{0}: nessun gioco su questo disco (default.xex)");
            a("{0}: this package belongs to another game ({1})", "{0}: этот пакет от другой игры ({1})",
              "{0} : ce paquet appartient à un autre jeu ({1})", "{0}: dieses Paket gehört zu einem anderen Spiel ({1})",
              "{0}: este paquete es de otro juego ({1})", "{0}: questo pacchetto appartiene a un altro gioco ({1})");
            a("Not enough space in {0}: {1} needed, {2} free", "Недостаточно места в {0}: нужно {1}, свободно {2}",
              "Espace insuffisant dans {0} : {1} nécessaires, {2} libres", "Nicht genug Platz in {0}: {1} nötig, {2} frei",
              "No hay espacio suficiente en {0}: se necesitan {1}, libres {2}", "Spazio insufficiente in {0}: servono {1}, liberi {2}");
            a("Choose an Xbox 360 disc from Europe or the USA.", "Выберите европейский или американский диск для Xbox 360.",
              "Sélectionnez un disque Xbox 360 européen ou américain.", "Wähle eine Xbox-360-Disc aus Europa oder den USA.",
              "Selecciona un disco de Xbox 360 de Europa o EE. UU.", "Seleziona un disco Xbox 360 europeo o statunitense.");
            a("This package does not include the USA executable.", "В этом пакете нет исполняемого файла для американского издания.",
              "Ce paquet ne contient pas l’exécutable américain.", "Dieses Paket enthält die US-Programmdatei nicht.",
              "Este paquete no incluye el ejecutable estadounidense.", "Questo pacchetto non include l’eseguibile statunitense.");
            a("Choose the USA Title Update 2 (TU_12K21VO_…).", "Выберите американский Title Update 2 (TU_12K21VO_…).",
              "Sélectionnez le Title Update 2 américain (TU_12K21VO_…).", "Wähle das US-amerikanische Title Update 2 (TU_12K21VO_…).",
              "Selecciona el Title Update 2 estadounidense (TU_12K21VO_…).", "Seleziona il Title Update 2 statunitense (TU_12K21VO_…).");
            a("This is the wrong update: Title Update 2 of the European release is required (TU_12K222C_…)",
              "Это не то обновление: нужно Title Update 2 европейского издания (TU_12K222C_…)",
              "C'est une autre mise à jour : il faut le Title Update 2 de l'édition européenne (TU_12K222C_…)",
              "Das ist ein anderes Update: Benötigt wird Title Update 2 der europäischen Version (TU_12K222C_…)",
              "Es otra actualización: se necesita el Title Update 2 de la edición europea (TU_12K222C_…)",
              "È un altro aggiornamento: serve il Title Update 2 dell'edizione europea (TU_12K222C_…)");
            a("The game files are not installed: choose a game image", "Файлы игры не установлены: выберите образ игры",
              "Les fichiers du jeu ne sont pas installés : choisissez une image du jeu",
              "Die Spieldateien sind nicht installiert: wähle ein Spiel-Image",
              "Los archivos del juego no están instalados: elige una imagen del juego",
              "I file del gioco non sono installati: scegli un'immagine del gioco");
            a("Title Update 2 is not installed: choose the update file", "Title Update 2 не установлено: выберите файл обновления",
              "Le Title Update 2 n'est pas installé : choisissez le fichier de mise à jour",
              "Title Update 2 ist nicht installiert: wähle die Update-Datei",
              "El Title Update 2 no está instalado: elige el archivo de la actualización",
              "Il Title Update 2 non è installato: scegli il file dell'aggiornamento");
            a("choose the game first", "сначала выберите игру", "choisissez d'abord le jeu", "zuerst das Spiel wählen",
              "elige primero el juego", "scegli prima il gioco");
            a("choose Title Update 2 first", "сначала выберите Title Update 2", "choisissez d'abord le Title Update 2",
              "zuerst Title Update 2 wählen", "elige primero el Title Update 2", "scegli prima il Title Update 2");
            a("Choose the game first, then Title Update 2", "Сначала выберите игру, затем Title Update 2",
              "Choisissez d'abord le jeu, puis le Title Update 2", "Wähle zuerst das Spiel, dann Title Update 2",
              "Elige primero el juego y luego el Title Update 2", "Scegli prima il gioco, poi il Title Update 2");
            a("Choose Title Update 2 first, then the DLC", "Сначала выберите Title Update 2, затем DLC",
              "Choisissez d'abord le Title Update 2, puis les DLC", "Wähle zuerst Title Update 2, dann die DLC",
              "Elige primero el Title Update 2 y luego los DLC", "Scegli prima il Title Update 2, poi i DLC");

            // --- Uninstall, confirmations ---
            a("OK", "OK", "OK", "OK", "Aceptar", "OK");
            a("DELETE", "УДАЛИТЬ", "SUPPRIMER", "LÖSCHEN", "ELIMINAR", "ELIMINA");
            a("Uninstall the game", "Удалить игру", "Désinstaller le jeu", "Spiel deinstallieren", "Desinstalar el juego", "Disinstalla il gioco");
            a("UNINSTALL", "УДАЛИТЬ", "DÉSINSTALLER", "DEINSTALLIEREN", "DESINSTALAR", "DISINSTALLA");
            a("UNINSTALL THE GAME", "УДАЛЕНИЕ ИГРЫ", "DÉSINSTALLER LE JEU", "SPIEL DEINSTALLIEREN", "DESINSTALAR EL JUEGO", "DISINSTALLA IL GIOCO");
            a("Delete the installed game files (the assets folder). Saves are kept unless you choose otherwise.",
              "Удалить установленные файлы игры (папку assets). Сохранения остаются, если не выбрать иное.",
              "Supprimer les fichiers du jeu installés (le dossier assets). Les sauvegardes sont conservées, sauf choix contraire.",
              "Die installierten Spieldateien löschen (den Ordner assets). Spielstände bleiben, außer du wählst es anders.",
              "Eliminar los archivos del juego instalados (la carpeta assets). Las partidas se conservan salvo que elijas lo contrario.",
              "Elimina i file del gioco installati (la cartella assets). I salvataggi restano, salvo diversa scelta.");
            a("The game files will be deleted from {0} ({1}). To play again, install the game from your copy. Downloadable content stays in the dlc folder.",
              "Файлы игры будут удалены из {0} ({1}). Чтобы снова играть, установите игру из своей копии. Дополнения (DLC) остаются в папке dlc.",
              "Les fichiers du jeu seront supprimés de {0} ({1}). Pour rejouer, installez le jeu depuis votre copie. Les DLC restent dans le dossier dlc.",
              "Die Spieldateien werden aus {0} gelöscht ({1}). Um wieder zu spielen, installiere das Spiel aus deiner Kopie. Die DLC bleiben im Ordner dlc.",
              "Los archivos del juego se eliminarán de {0} ({1}). Para volver a jugar, instala el juego desde tu copia. Los DLC se quedan en la carpeta dlc.",
              "I file del gioco saranno eliminati da {0} ({1}). Per giocare di nuovo, installa il gioco dalla tua copia. I DLC restano nella cartella dlc.");
            a("Moving the DLC to the game folder...", "Перенос DLC в папку игры...", "Déplacement des DLC dans le dossier du jeu...",
              "Die DLC werden in den Spielordner verschoben...", "Moviendo los DLC a la carpeta del juego...",
              "Spostamento dei DLC nella cartella del gioco...");
            a("DLC moved to the game folder: {0}", "DLC перенесены в папку игры: {0}", "DLC déplacés dans le dossier du jeu : {0}",
              "DLC in den Spielordner verschoben: {0}", "DLC movidos a la carpeta del juego: {0}", "DLC spostati nella cartella del gioco: {0}");
            a("Could not move the DLC to the game folder: {0}", "Не удалось перенести DLC в папку игры: {0}",
              "Impossible de déplacer les DLC dans le dossier du jeu : {0}", "Die DLC konnten nicht in den Spielordner verschoben werden: {0}",
              "No se pudieron mover los DLC a la carpeta del juego: {0}", "Impossibile spostare i DLC nella cartella del gioco: {0}");
            a("Also delete the saves of every profile", "Также удалить сохранения всех профилей", "Supprimer aussi les sauvegardes de tous les profils",
              "Auch die Spielstände aller Profile löschen", "Eliminar también las partidas de todos los perfiles", "Elimina anche i salvataggi di tutti i profili");
            a("Could not delete everything: {0}", "Удалить всё не удалось: {0}", "Impossible de tout supprimer : {0}",
              "Nicht alles konnte gelöscht werden: {0}", "No se pudo eliminar todo: {0}", "Impossibile eliminare tutto: {0}");
            a("The game and the saves are deleted", "Игра и сохранения удалены", "Le jeu et les sauvegardes sont supprimés",
              "Spiel und Spielstände sind gelöscht", "El juego y las partidas se han eliminado", "Gioco e salvataggi eliminati");
            a("The game is uninstalled, the saves are kept", "Игра удалена, сохранения остались", "Le jeu est désinstallé, les sauvegardes sont conservées",
              "Das Spiel ist deinstalliert, die Spielstände bleiben", "El juego se ha desinstalado, las partidas se conservan", "Gioco disinstallato, i salvataggi restano");

            // --- Unlock All ---
            a("Unlock All (cheat)", "Открыть всё (чит)", "Tout débloquer (triche)", "Alles freischalten (Cheat)", "Desbloquear todo (truco)", "Sblocca tutto (trucco)");
            a("UNLOCK ALL", "ОТКРЫТЬ ВСЁ", "TOUT DÉBLOQUER", "ALLES FREISCHALTEN", "DESBLOQUEAR TODO", "SBLOCCA TUTTO");
            a("TURN ON", "ВКЛЮЧИТЬ", "ACTIVER", "EINSCHALTEN", "ACTIVAR", "ATTIVA");
            a("The game will unlock the Professional difficulty and give 9,999,999 money in the current profile. " +
              "This is saved in the profile and stays after the cheat is turned off. Turn it on?",
              "Игра откроет сложность «Профессионал» и даст 9 999 999 денег в текущем профиле. " +
              "Это сохранится в профиле и останется после выключения чита. Включить?",
              "Le jeu débloquera la difficulté Professionnel et donnera 9 999 999 d'argent dans le profil actuel. " +
              "C'est enregistré dans le profil et reste après la désactivation de la triche. Activer ?",
              "Das Spiel schaltet den Schwierigkeitsgrad Profi frei und gibt 9.999.999 Geld im aktuellen Profil. " +
              "Das wird im Profil gespeichert und bleibt nach dem Ausschalten des Cheats. Einschalten?",
              "El juego desbloqueará la dificultad Profesional y dará 9.999.999 de dinero en el perfil actual. " +
              "Se guarda en el perfil y se mantiene al desactivar el truco. ¿Activarlo?",
              "Il gioco sbloccherà la difficoltà Professionista e darà 9.999.999 di denaro nel profilo attuale. " +
              "Viene salvato nel profilo e resta dopo aver disattivato il trucco. Attivarlo?");
            a("Unlocks every difficulty and gives 9,999,999 money (kept at the maximum while on). " +
              "Saved in the current profile. Has no effect in online co-op.",
              "Открывает все сложности и даёт 9 999 999 денег (пока включено, деньги держатся на максимуме). " +
              "Сохраняется в текущем профиле. В сетевом кооперативе не действует.",
              "Débloque toutes les difficultés et donne 9 999 999 d'argent (maintenu au maximum tant que c'est activé). " +
              "Enregistré dans le profil actuel. Sans effet en coop en ligne.",
              "Schaltet alle Schwierigkeitsgrade frei und gibt 9.999.999 Geld (bleibt beim Maximum, solange an). " +
              "Wird im aktuellen Profil gespeichert. Im Online-Koop ohne Wirkung.",
              "Desbloquea todas las dificultades y da 9.999.999 de dinero (se mantiene al máximo mientras está activado). " +
              "Se guarda en el perfil actual. Sin efecto en el cooperativo en línea.",
              "Sblocca tutte le difficoltà e dà 9.999.999 di denaro (resta al massimo finché è attivo). " +
              "Salvato nel profilo attuale. Nessun effetto nella co-op online.");

            // --- Profiles ---
            a("PROFILES", "ПРОФИЛИ", "PROFILS", "PROFILE", "PERFILES", "PROFILI");
            a("PROFILE", "ПРОФИЛЬ", "PROFIL", "PROFIL", "PERFIL", "PROFILO");
            a("Profile", "Профиль", "Profil", "Profil", "Perfil", "Profilo");
            a("Main", "Основной", "Principal", "Hauptprofil", "Principal", "Principale");
            a("Profile {0}", "Профиль {0}", "Profil {0}", "Profil {0}", "Perfil {0}", "Profilo {0}");
            a("Profile {0}: {1}", "Профиль {0}: {1}", "Profil {0} : {1}", "Profil {0}: {1}", "Perfil {0}: {1}", "Profilo {0}: {1}");
            a("no saves yet", "сохранений пока нет", "pas encore de sauvegarde", "noch keine Spielstände", "aún no hay partidas", "nessun salvataggio");
            a("Video device", "Видеоустройство", "Périphérique vidéo", "Grafikgerät", "Dispositivo de vídeo", "Dispositivo video");
            a("AUTO (FASTEST)", "АВТО (САМОЕ БЫСТРОЕ)", "AUTO (LE PLUS RAPIDE)", "AUTO (SCHNELLSTES)", "AUTO (EL MÁS RÁPIDO)", "AUTO (IL PIÙ VELOCE)");
            a("{0} GB", "{0} ГБ", "{0} Go", "{0} GB", "{0} GB", "{0} GB");
            a("{0} MB", "{0} МБ", "{0} Mo", "{0} MB", "{0} MB", "{0} MB");
            a("The video device the game renders on. Auto takes the fastest one: the graphics card, not the one " +
              "built into the processor. Pick the built-in one to save power on a laptop, or a card by hand when " +
              "the game picks the wrong one. Applies from the next start of the game.",
              "Видеоустройство, на котором рисует игра. Авто берёт самое быстрое: видеокарту, а не встроенную в процессор. " +
              "Встроенную можно выбрать, чтобы экономить заряд ноутбука, а карту вручную, если игра выбрала не ту. " +
              "Действует со следующего запуска игры.",
              "Le périphérique vidéo sur lequel le jeu s'affiche. Auto prend le plus rapide : la carte graphique, pas celle " +
              "intégrée au processeur. Choisissez l'intégrée pour économiser la batterie d'un portable, ou une carte à la main " +
              "si le jeu choisit la mauvaise. Pris en compte au prochain lancement du jeu.",
              "Das Grafikgerät, auf dem das Spiel rendert. Auto nimmt das schnellste: die Grafikkarte, nicht die im Prozessor " +
              "eingebaute. Die eingebaute spart Akku beim Laptop; eine Karte von Hand wählen, wenn das Spiel die falsche nimmt. " +
              "Gilt ab dem nächsten Spielstart.",
              "El dispositivo de vídeo en el que se dibuja el juego. Auto elige el más rápido: la tarjeta gráfica, no la " +
              "integrada en el procesador. Elige la integrada para ahorrar batería en un portátil, o una tarjeta a mano si el " +
              "juego elige la equivocada. Se aplica desde el próximo inicio del juego.",
              "Il dispositivo video su cui gira il gioco. Auto sceglie il più veloce: la scheda video, non quella integrata " +
              "nel processore. Scegli quella integrata per risparmiare batteria su un portatile, o una scheda a mano se il " +
              "gioco sceglie quella sbagliata. Vale dal prossimo avvio del gioco.");
            a("Time played", "Время в игре", "Temps de jeu", "Spielzeit", "Tiempo de juego", "Tempo di gioco");
            a("Time played: {0}", "Время в игре: {0}", "Temps de jeu : {0}", "Spielzeit: {0}", "Tiempo de juego: {0}", "Tempo di gioco: {0}");
            a("{0} h", "{0} ч", "{0} h", "{0} Std.", "{0} h", "{0} h");
            a("{0} min", "{0} мин", "{0} min", "{0} Min.", "{0} min", "{0} min");
            a("none yet", "пока нет", "pas encore", "noch keine", "aún no", "ancora nessuno");
            a("Last checkpoint: {0}", "Последний чекпоинт: {0}", "Dernier point de contrôle : {0}", "Letzter Checkpoint: {0}",
              "Último punto de control: {0}", "Ultimo checkpoint: {0}");
            a("Money: {0}", "Деньги: {0}", "Argent : {0}", "Geld: {0}", "Dinero: {0}", "Denaro: {0}");
            a("The profile the game starts with. Each profile has its own saves, game settings, money and unlocks; downloadable content is shared.",
              "Профиль, с которым запускается игра. У каждого профиля свои сохранения, настройки игры, деньги и разблокированное; дополнения (DLC) общие.",
              "Le profil avec lequel le jeu démarre. Chaque profil a ses sauvegardes, ses réglages du jeu, son argent et ses déblocages ; les DLC sont communs.",
              "Das Profil, mit dem das Spiel startet. Jedes Profil hat eigene Spielstände, Spieleinstellungen, Geld und Freischaltungen; die DLC sind gemeinsam.",
              "El perfil con el que se inicia el juego. Cada perfil tiene sus partidas, ajustes del juego, dinero y desbloqueos; los DLC son compartidos.",
              "Il profilo con cui parte il gioco. Ogni profilo ha i suoi salvataggi, impostazioni di gioco, denaro e sblocchi; i DLC sono condivisi.");
            a("New profile name", "Имя нового профиля", "Nom du nouveau profil", "Name des neuen Profils", "Nombre del nuevo perfil", "Nome del nuovo profilo");
            a("Name for a new profile. Leave empty to use the suggested one.", "Имя нового профиля. Если пусто — предложенное.",
              "Le nom d'un nouveau profil. Vide : celui proposé.", "Der Name eines neuen Profils. Leer: der vorgeschlagene.",
              "El nombre de un nuevo perfil. Vacío: el propuesto.", "Il nome di un nuovo profilo. Vuoto: quello proposto.");
            a("Create profile", "Создать профиль", "Créer un profil", "Profil erstellen", "Crear perfil", "Crea profilo");
            a("Create a new profile with the name above and switch to it. The game starts it from scratch.",
              "Создать новый профиль с этим именем и переключиться на него. Игра начнётся с самого начала.",
              "Créer un profil vide avec le nom ci-dessus et passer dessus. Le jeu le commence depuis le début.",
              "Ein leeres Profil mit dem Namen oben erstellen und dorthin wechseln. Das Spiel beginnt es von vorn.",
              "Crear un perfil vacío con el nombre de arriba y cambiar a él. El juego lo empieza desde el principio.",
              "Crea un profilo vuoto con il nome sopra e passa a quello. Il gioco lo inizia dal principio.");
            a("Delete profile", "Удалить профиль", "Supprimer le profil", "Profil löschen", "Eliminar perfil", "Elimina profilo");
            a("Delete the current profile with all its saves. The main profile cannot be deleted.",
              "Удалить текущий профиль со всеми сохранениями. Основной профиль удалить нельзя.",
              "Supprimer le profil actuel avec toutes ses sauvegardes. Le profil principal ne peut pas être supprimé.",
              "Das aktuelle Profil mit allen Spielständen löschen. Das Hauptprofil kann nicht gelöscht werden.",
              "Eliminar el perfil actual con todas sus partidas. El perfil principal no se puede eliminar.",
              "Elimina il profilo attuale con tutti i salvataggi. Il profilo principale non si può eliminare.");
            a("Profiles other than the main one are kept in Documents\\armyoftworecomp_profiles, or in AppData\\Local\\armyoftworecomp_profiles if Documents cannot be written to.",
              "Профили, кроме основного, хранятся в Documents\\armyoftworecomp_profiles, а если в Documents нельзя писать, то в AppData\\Local\\armyoftworecomp_profiles.",
              "Les profils autres que le principal sont dans Documents\\armyoftworecomp_profiles, ou dans AppData\\Local\\armyoftworecomp_profiles si Documents n'est pas accessible en écriture.",
              "Profile außer dem Hauptprofil liegen in Documents\\armyoftworecomp_profiles oder, wenn Documents nicht beschreibbar ist, in AppData\\Local\\armyoftworecomp_profiles.",
              "Los perfiles distintos del principal se guardan en Documents\\armyoftworecomp_profiles, o en AppData\\Local\\armyoftworecomp_profiles si no se puede escribir en Documents.",
              "I profili diversi dal principale si trovano in Documents\\armyoftworecomp_profiles, oppure in AppData\\Local\\armyoftworecomp_profiles se in Documents non si può scrivere.");
            a("Enter a name for the profile", "Введите имя профиля", "Entrez un nom pour le profil", "Gib einen Namen für das Profil ein",
              "Escribe un nombre para el perfil", "Inserisci un nome per il profilo");
            a("This name cannot be used for a profile", "Такое имя для профиля не подходит", "Ce nom ne peut pas servir pour un profil",
              "Dieser Name ist für ein Profil nicht möglich", "Ese nombre no sirve para un perfil", "Questo nome non può essere usato per un profilo");
            a("A profile named {0} already exists", "Профиль {0} уже есть", "Un profil nommé {0} existe déjà", "Ein Profil namens {0} gibt es schon",
              "Ya existe un perfil llamado {0}", "Esiste già un profilo chiamato {0}");
            a("Could not create the profile: {0}", "Не удалось создать профиль: {0}", "Impossible de créer le profil : {0}",
              "Profil konnte nicht erstellt werden: {0}", "No se pudo crear el perfil: {0}", "Impossibile creare il profilo: {0}");
            a("Profile {0} created", "Профиль {0} создан", "Profil {0} créé", "Profil {0} erstellt", "Perfil {0} creado", "Profilo {0} creato");
            a("DELETE PROFILE", "УДАЛЕНИЕ ПРОФИЛЯ", "SUPPRIMER LE PROFIL", "PROFIL LÖSCHEN", "ELIMINAR PERFIL", "ELIMINA PROFILO");
            a("Profile {0} and all its saves will be deleted for good ({1}).", "Профиль {0} и все его сохранения будут удалены навсегда ({1}).",
              "Le profil {0} et toutes ses sauvegardes seront supprimés définitivement ({1}).",
              "Das Profil {0} und alle seine Spielstände werden endgültig gelöscht ({1}).",
              "El perfil {0} y todas sus partidas se eliminarán para siempre ({1}).",
              "Il profilo {0} e tutti i suoi salvataggi saranno eliminati per sempre ({1}).");
            a("Could not delete the profile: {0}", "Не удалось удалить профиль: {0}", "Impossible de supprimer le profil : {0}",
              "Profil konnte nicht gelöscht werden: {0}", "No se pudo eliminar el perfil: {0}", "Impossibile eliminare il profilo: {0}");
            a("Profile {0} deleted", "Профиль {0} удалён", "Profil {0} supprimé", "Profil {0} gelöscht", "Perfil {0} eliminado", "Profilo {0} eliminato");

            // Missions (the last checkpoint of a profile)
            a("Somalia", "Сомали", "Somalie", "Somalia", "Somalia", "Somalia");
            a("Afghanistan", "Афганистан", "Afghanistan", "Afghanistan", "Afganistán", "Afghanistan");
            a("Iraq", "Ирак", "Irak", "Irak", "Irak", "Iraq");
            a("Aircraft carrier", "Авианосец", "Porte-avions", "Flugzeugträger", "Portaaviones", "Portaerei");
            a("China", "Китай", "Chine", "China", "China", "Cina");
            a("Miami", "Майами", "Miami", "Miami", "Miami", "Miami");
            a("Kiev", "Киев", "Kiev", "Kiew", "Kiev", "Kiev");
            a("Miami (alternate ending)", "Майами (альтернативная концовка)", "Miami (fin alternative)", "Miami (alternatives Ende)",
              "Miami (final alternativo)", "Miami (finale alternativo)");
            a("The collected diagnostics exceed the upload limit. Try without the dump.", "Собранные данные превышают лимит отправки. Попробуйте без дампа.", "Les données de diagnostic dépassent la limite d’envoi. Réessayez sans le fichier de plantage.", "Die Diagnosedaten überschreiten das Upload-Limit. Versuche es ohne Absturzabbild.", "Los datos de diagnóstico superan el límite de envío. Inténtalo sin el volcado.", "I dati diagnostici superano il limite di invio. Riprova senza il dump.");
            // Problem and crash reports.
            a("Report a problem", "Сообщить о проблеме", "Signaler un problème", "Problem melden", "Informar de un problema", "Segnala un problema");
            a("REPORT A PROBLEM", "ОТЧЁТ ОБ ОШИБКЕ", "SIGNALER UN PROBLÈME", "PROBLEM MELDEN", "INFORMAR ERROR", "SEGNALA PROBLEMA");
            a("REPORT", "ОТПРАВИТЬ", "SIGNALER", "MELDEN", "INFORMAR", "SEGNALA");
            a("Send a problem report with recent logs and optional crash dumps.", "Отправить отчёт с последними логами и, при желании, дампами вылета.", "Envoyer un rapport avec les journaux récents et, au choix, les fichiers de plantage.", "Einen Bericht mit aktuellen Protokollen und optional Absturzabbildern senden.", "Enviar un informe con los registros recientes y, opcionalmente, volcados de fallo.", "Invia una segnalazione con i registri recenti e, facoltativamente, i dump degli arresti.");
            a("The game closed unexpectedly", "Игра завершилась неожиданно", "Le jeu s’est fermé de façon inattendue", "Das Spiel wurde unerwartet beendet", "El juego se cerró inesperadamente", "Il gioco si è chiuso inaspettatamente");
            a("Problem type:", "Тип проблемы:", "Type de problème :", "Art des Problems:", "Tipo de problema:", "Tipo di problema:");
            a("Other problem", "Другая проблема", "Autre problème", "Anderes Problem", "Otro problema", "Altro problema");
            a("Crash", "Вылет", "Plantage", "Absturz", "Cierre inesperado", "Arresto anomalo");
            a("Freeze", "Зависание", "Blocage", "Einfrieren", "Bloqueo", "Blocco");
            a("Network", "Сеть", "Réseau", "Netzwerk", "Red", "Rete");
            a("Graphics", "Графика", "Graphismes", "Grafik", "Gráficos", "Grafica");
            a("Audio", "Звук", "Audio", "Audio", "Audio", "Audio");
            a("Installation", "Установка", "Installation", "Installation", "Instalación", "Installazione");
            a("Describe what happened (optional). Recent game and launcher logs will be collected automatically.", "Опишите проблему (необязательно). Последние логи игры и лаунчера будут собраны автоматически.", "Décrivez le problème (facultatif). Les journaux récents du jeu et du lanceur seront collectés automatiquement.", "Beschreibe das Problem (optional). Aktuelle Protokolle von Spiel und Launcher werden automatisch gesammelt.", "Describe el problema (opcional). Se recopilarán automáticamente los registros recientes del juego y del lanzador.", "Descrivi il problema (facoltativo). I registri recenti del gioco e del launcher saranno raccolti automaticamente.");
            a("Include this crash dump, if available", "Добавить дамп этого вылета, если он доступен", "Inclure le fichier de ce plantage, s’il est disponible", "Absturzabbild hinzufügen, falls vorhanden", "Incluir el volcado de este fallo, si está disponible", "Includi il dump di questo arresto, se disponibile");
            a("Include the latest crash or freeze dump, if available", "Добавить последние дампы вылета и зависания", "Inclure les derniers fichiers de plantage ou de blocage disponibles", "Letzte Absturz- oder Einfrierabbilder hinzufügen, falls vorhanden", "Incluir los últimos volcados de fallo o bloqueo disponibles", "Includi gli ultimi dump di arresto o blocco disponibili");
            a("Logs and dumps may contain personal information. Dumps can contain fragments of memory. Review your message and send only if you agree. Active reports are kept for 90 days; backups may be retained longer.", "Логи и дампы могут содержать личные данные и фрагменты памяти. Нажимая «Отправить», вы соглашаетесь передать их. Отчёты хранятся 90 дней, резервные копии — возможно дольше.", "Les journaux et fichiers de diagnostic peuvent contenir des données personnelles et des fragments de mémoire. En envoyant, vous acceptez leur transmission. Les rapports actifs sont conservés 90 jours ; les sauvegardes peuvent être conservées plus longtemps.", "Protokolle und Abbilder können persönliche Daten und Speicherinhalte enthalten. Mit dem Senden stimmst du der Übertragung zu. Aktive Berichte werden 90 Tage aufbewahrt; Sicherungen möglicherweise länger.", "Los registros y volcados pueden contener datos personales y fragmentos de memoria. Al enviar, aceptas su transmisión. Los informes activos se conservan 90 días; las copias de seguridad pueden conservarse más tiempo.", "I registri e i dump possono contenere dati personali e frammenti di memoria. Inviando, acconsenti alla loro trasmissione. Le segnalazioni attive sono conservate per 90 giorni; i backup potrebbero durare di più.");
            a("Send report", "Отправить", "Envoyer", "Senden", "Enviar", "Invia");
            a("Close report", "Закрыть", "Fermer", "Schließen", "Cerrar", "Chiudi");
            a("Collecting logs and sending…", "Собираем логи и отправляем…", "Collecte et envoi des journaux…", "Protokolle werden gesammelt und gesendet…", "Recopilando y enviando registros…", "Raccolta e invio dei registri…");
            a("Report sent: {0}", "Отчёт отправлен: {0}", "Rapport envoyé : {0}", "Bericht gesendet: {0}", "Informe enviado: {0}", "Segnalazione inviata: {0}");
            a("Report sent. ID: {0}", "Отчёт отправлен. Номер: {0}", "Rapport envoyé. Identifiant : {0}", "Bericht gesendet. Kennung: {0}", "Informe enviado. ID: {0}", "Segnalazione inviata. ID: {0}");
            a("Some large or unreadable files were skipped or shortened: {0}", "Большие или недоступные файлы пропущены или сокращены: {0}", "Certains fichiers volumineux ou illisibles ont été ignorés ou raccourcis : {0}", "Große oder unlesbare Dateien wurden übersprungen oder gekürzt: {0}", "Se omitieron o acortaron algunos archivos grandes o ilegibles: {0}", "Alcuni file troppo grandi o illeggibili sono stati saltati o ridotti: {0}");
            a("Could not send. Check your connection and try again.", "Не удалось отправить. Проверьте подключение и повторите.", "Envoi impossible. Vérifiez votre connexion et réessayez.", "Senden fehlgeschlagen. Prüfe deine Verbindung und versuche es erneut.", "No se pudo enviar. Comprueba la conexión e inténtalo de nuevo.", "Invio non riuscito. Controlla la connessione e riprova.");
            return t;
        }
    }
}
