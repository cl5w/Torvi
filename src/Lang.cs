using System.Globalization;

namespace Torvi
{
    static class L
    {
        public static string On, OnSub, Off, OffSub, Active, Data, Autostart, Open, Exit, Enable, Disable,
            Version, ConflictTitle, ConflictBody, ConflictDone, ConflictFail, PortBusy, StillRunning, Minimize, Close,
            Subtitle, StatusLabel, ProxyLabel, StateOn, StateOff, Hide,
            NavStatus, NavSettings, NavAbout, Protection, AutostartSub, CheckTitle, CheckSub, CheckNow, NoConflicts, AboutText, License;

        public static string StartupShort, AboutLine, RingOn, RingOff, TapHint, StatsLine, CheckMenu, QuitTitle, QuitSub, Uninstalled, UpdateAvail, Updating, UpdateFail, UpdTitle, UpdSub;

        public static void Init()
        {
            InitMain();
            InitNav();
            switch (CultureInfo.CurrentUICulture.TwoLetterISOLanguageName)
            {
                case "tr": UpdateAvail = "Güncelle: sürüm {0}"; Updating = "Güncelleniyor…"; UpdateFail = "Güncelleme yüklenemedi. Sürüm sayfasını açıp dosyayı elle indirmek ister misiniz?"; UpdTitle = "Güncellemeleri denetle"; UpdSub = "Yeni bir sürüm çıktığında GitHub üzerinden haber verir."; Uninstalled = "Torvi ayarları, başlangıç kaydı ve Başlat menüsü kısayolu kaldırıldı. Torvi.exe dosyasını silebilirsiniz."; QuitTitle = "Torvi'yi kapat"; QuitSub = "Proxy kapanır ve uygulama tamamen sonlanır."; CheckMenu = "Çakışan yazılımları denetle"; RingOn = "Korunuyor"; RingOff = "Kapalı"; TapHint = "Halkaya tıklayın"; StatsLine = "{0} bağlantı  ·  {1}"; break;
                case "de": UpdateAvail = "Aktualisieren auf Version {0}"; Updating = "Wird aktualisiert…"; UpdateFail = "Das Update konnte nicht installiert werden. Möchten Sie die Release-Seite öffnen und die Datei manuell herunterladen?"; UpdTitle = "Nach Updates suchen"; UpdSub = "Meldet sich über GitHub, wenn eine neue Version erscheint."; Uninstalled = "Einstellungen, Autostart-Eintrag und Startmenü-Verknüpfung von Torvi wurden entfernt. Sie können Torvi.exe jetzt löschen."; QuitTitle = "Torvi beenden"; QuitSub = "Der Proxy wird deaktiviert und die App vollständig beendet."; CheckMenu = "Nach Konfliktsoftware suchen"; RingOn = "Geschützt"; RingOff = "Aus"; TapHint = "Auf den Ring klicken"; StatsLine = "{0} Verbindungen  ·  {1}"; break;
                case "fr": UpdateAvail = "Mettre à jour vers la version {0}"; Updating = "Mise à jour…"; UpdateFail = "La mise à jour a échoué. Voulez-vous ouvrir la page des versions pour télécharger le fichier manuellement ?"; UpdTitle = "Rechercher les mises à jour"; UpdSub = "Vous prévient via GitHub lorsqu'une nouvelle version paraît."; Uninstalled = "Les paramètres, le démarrage automatique et le raccourci du menu Démarrer de Torvi ont été supprimés. Vous pouvez supprimer Torvi.exe."; QuitTitle = "Quitter Torvi"; QuitSub = "Le proxy est désactivé et l'application se ferme complètement."; CheckMenu = "Rechercher les logiciels en conflit"; RingOn = "Protégé"; RingOff = "Désactivé"; TapHint = "Cliquez sur l'anneau"; StatsLine = "{0} connexions  ·  {1}"; break;
                case "es": UpdateAvail = "Actualizar a la versión {0}"; Updating = "Actualizando…"; UpdateFail = "No se pudo instalar la actualización. ¿Desea abrir la página de versiones y descargar el archivo manualmente?"; UpdTitle = "Buscar actualizaciones"; UpdSub = "Avisa a través de GitHub cuando sale una nueva versión."; Uninstalled = "Se eliminaron la configuración, el inicio automático y el acceso directo del menú Inicio de Torvi. Ya puede borrar Torvi.exe."; QuitTitle = "Cerrar Torvi"; QuitSub = "El proxy se desactiva y la aplicación se cierra por completo."; CheckMenu = "Buscar software en conflicto"; RingOn = "Protegido"; RingOff = "Desactivado"; TapHint = "Haga clic en el anillo"; StatsLine = "{0} conexiones  ·  {1}"; break;
                case "ru": UpdateAvail = "Обновить до версии {0}"; Updating = "Обновление…"; UpdateFail = "Не удалось установить обновление. Открыть страницу релизов, чтобы скачать файл вручную?"; UpdTitle = "Проверять обновления"; UpdSub = "Сообщает через GitHub о выходе новой версии."; Uninstalled = "Настройки, автозапуск и ярлык Torvi в меню «Пуск» удалены. Теперь можно удалить Torvi.exe."; QuitTitle = "Закрыть Torvi"; QuitSub = "Прокси отключается, приложение полностью закрывается."; CheckMenu = "Найти конфликтующее ПО"; RingOn = "Защищено"; RingOff = "Выключено"; TapHint = "Нажмите на кольцо"; StatsLine = "Соединений: {0}  ·  {1}"; break;
                case "az": UpdateAvail = "Yenilə: versiya {0}"; Updating = "Yenilənir…"; UpdateFail = "Yeniləmə quraşdırıla bilmədi. Buraxılış səhifəsini açıb faylı əl ilə endirmək istəyirsiniz?"; UpdTitle = "Yeniləmələri yoxla"; UpdSub = "Yeni versiya çıxanda GitHub vasitəsilə xəbər verir."; Uninstalled = "Torvi ayarları, avtomatik başlatma və Başlat menyusu qısayolu silindi. Torvi.exe faylını silə bilərsiniz."; QuitTitle = "Torvi-ni bağla"; QuitSub = "Proxy söndürülür və proqram tamamilə bağlanır."; CheckMenu = "Toqquşan proqramları yoxla"; RingOn = "Qorunur"; RingOff = "Söndürülüb"; TapHint = "Halqaya klikləyin"; StatsLine = "{0} bağlantı  ·  {1}"; break;
                default: UpdateAvail = "Update to version {0}"; Updating = "Updating…"; UpdateFail = "The update could not be installed. Open the releases page to download it manually?"; UpdTitle = "Check for updates"; UpdSub = "Lets you know through GitHub when a new version is out."; Uninstalled = "Torvi settings, the startup entry and the Start menu shortcut were removed. You can now delete Torvi.exe."; QuitTitle = "Quit Torvi"; QuitSub = "The proxy is turned off and the app closes completely."; CheckMenu = "Check for conflicting software"; RingOn = "Protected"; RingOff = "Off"; TapHint = "Click the ring"; StatsLine = "{0} connections  ·  {1}"; break;
            }
            switch (CultureInfo.CurrentUICulture.TwoLetterISOLanguageName)
            {
                case "tr": StartupShort = "Başlangıç"; break;
                case "de": StartupShort = "Autostart"; break;
                case "fr": StartupShort = "Démarrage"; break;
                case "es": StartupShort = "Inicio"; break;
                case "ru": StartupShort = "Автозапуск"; break;
                case "az": StartupShort = "Başlanğıc"; break;
                default: StartupShort = "Startup"; break;
            }
            switch (CultureInfo.CurrentUICulture.TwoLetterISOLanguageName)
            {
                case "tr": Subtitle = "DPI engellerini aşmak için yerel proxy"; StatusLabel = "Durum"; ProxyLabel = "Proxy adresi"; StateOn = "Etkin"; StateOff = "Devre dışı"; Hide = "Gizle"; break;
                case "de": Subtitle = "Lokaler Proxy zur Umgehung von DPI-Sperren"; StatusLabel = "Status"; ProxyLabel = "Proxy-Adresse"; StateOn = "Aktiv"; StateOff = "Deaktiviert"; Hide = "Ausblenden"; break;
                case "fr": Subtitle = "Proxy local pour contourner le blocage DPI"; StatusLabel = "État"; ProxyLabel = "Adresse du proxy"; StateOn = "Actif"; StateOff = "Désactivé"; Hide = "Masquer"; break;
                case "es": Subtitle = "Proxy local para evitar bloqueos DPI"; StatusLabel = "Estado"; ProxyLabel = "Dirección del proxy"; StateOn = "Activo"; StateOff = "Desactivado"; Hide = "Ocultar"; break;
                case "ru": Subtitle = "Локальный прокси для обхода DPI-блокировок"; StatusLabel = "Состояние"; ProxyLabel = "Адрес прокси"; StateOn = "Включено"; StateOff = "Выключено"; Hide = "Скрыть"; break;
                case "az": Subtitle = "DPI bloklarını keçmək üçün yerli proxy"; StatusLabel = "Vəziyyət"; ProxyLabel = "Proxy ünvanı"; StateOn = "Aktiv"; StateOff = "Deaktiv"; Hide = "Gizlət"; break;
                default: Subtitle = "Local proxy for bypassing DPI blocking"; StatusLabel = "Status"; ProxyLabel = "Proxy address"; StateOn = "Enabled"; StateOff = "Disabled"; Hide = "Hide"; break;
            }
        }

        static void InitNav()
        {
            switch (CultureInfo.CurrentUICulture.TwoLetterISOLanguageName)
            {
                case "tr":
                    NavStatus = "Durum"; NavSettings = "Ayarlar"; NavAbout = "Hakkında"; Protection = "Koruma";
                    AutostartSub = "Oturum açtığınızda Torvi arka planda başlar.";
                    CheckTitle = "Çakışan yazılımlar"; CheckSub = "GoodbyeDPI, zapret ve benzeri araçları arar.";
                    CheckNow = "Şimdi denetle"; NoConflicts = "Çakışan bir yazılım bulunamadı.";
                    AboutText = "Torvi, DPI tabanlı erişim engellerini aşmak için geliştirilmiş açık kaynaklı, sürücü gerektirmeyen bir yerel proxy uygulamasıdır. Hiçbir veri toplamaz ve bağlantılarınızı üçüncü taraf sunuculara yönlendirmez.";
                    License = "MIT Lisansı";
                    break;
                case "de":
                    NavStatus = "Status"; NavSettings = "Einstellungen"; NavAbout = "Info"; Protection = "Schutz";
                    AutostartSub = "Torvi startet bei der Anmeldung im Hintergrund.";
                    CheckTitle = "Konfliktsoftware"; CheckSub = "Sucht nach GoodbyeDPI, zapret und ähnlichen Tools.";
                    CheckNow = "Jetzt prüfen"; NoConflicts = "Keine Konfliktsoftware gefunden.";
                    AboutText = "Torvi ist ein quelloffener, treiberloser lokaler Proxy zur Umgehung von DPI-basierten Sperren. Er sammelt keine Daten und leitet Ihre Verbindungen nicht über Server Dritter.";
                    License = "MIT-Lizenz";
                    break;
                case "fr":
                    NavStatus = "État"; NavSettings = "Paramètres"; NavAbout = "À propos"; Protection = "Protection";
                    AutostartSub = "Torvi démarre en arrière-plan à l'ouverture de session.";
                    CheckTitle = "Logiciels en conflit"; CheckSub = "Recherche GoodbyeDPI, zapret et outils similaires.";
                    CheckNow = "Vérifier"; NoConflicts = "Aucun logiciel en conflit trouvé.";
                    AboutText = "Torvi est un proxy local open source, sans pilote, destiné à contourner le blocage par DPI. Il ne collecte aucune donnée et ne fait pas transiter vos connexions par des serveurs tiers.";
                    License = "Licence MIT";
                    break;
                case "es":
                    NavStatus = "Estado"; NavSettings = "Configuración"; NavAbout = "Acerca de"; Protection = "Protección";
                    AutostartSub = "Torvi se inicia en segundo plano al iniciar sesión.";
                    CheckTitle = "Software en conflicto"; CheckSub = "Busca GoodbyeDPI, zapret y herramientas similares.";
                    CheckNow = "Comprobar"; NoConflicts = "No se encontró software en conflicto.";
                    AboutText = "Torvi es un proxy local de código abierto y sin controladores para evitar bloqueos basados en DPI. No recopila datos ni envía sus conexiones a servidores de terceros.";
                    License = "Licencia MIT";
                    break;
                case "ru":
                    NavStatus = "Состояние"; NavSettings = "Настройки"; NavAbout = "О программе"; Protection = "Защита";
                    AutostartSub = "Torvi запускается в фоне при входе в систему.";
                    CheckTitle = "Конфликтующее ПО"; CheckSub = "Ищет GoodbyeDPI, zapret и похожие инструменты.";
                    CheckNow = "Проверить"; NoConflicts = "Конфликтующее ПО не найдено.";
                    AboutText = "Torvi — локальный прокси с открытым исходным кодом для обхода DPI-блокировок, не требующий драйверов. Он не собирает данные и не направляет ваши соединения через сторонние серверы.";
                    License = "Лицензия MIT";
                    break;
                case "az":
                    NavStatus = "Vəziyyət"; NavSettings = "Ayarlar"; NavAbout = "Haqqında"; Protection = "Qoruma";
                    AutostartSub = "Sistemə daxil olduqda Torvi arxa planda başlayır.";
                    CheckTitle = "Toqquşan proqramlar"; CheckSub = "GoodbyeDPI, zapret və oxşar alətləri axtarır.";
                    CheckNow = "İndi yoxla"; NoConflicts = "Toqquşan proqram tapılmadı.";
                    AboutText = "Torvi DPI əsaslı blokları keçmək üçün açıq mənbəli, sürücü tələb etməyən yerli proxy proqramıdır. Heç bir məlumat toplamır və bağlantılarınızı üçüncü tərəf serverlərinə yönləndirmir.";
                    License = "MIT Lisenziyası";
                    break;
                default:
                    NavStatus = "Status"; NavSettings = "Settings"; NavAbout = "About"; Protection = "Protection";
                    AutostartSub = "Torvi starts in the background when you sign in.";
                    CheckTitle = "Conflicting software"; CheckSub = "Looks for GoodbyeDPI, zapret and similar tools.";
                    CheckNow = "Check now"; NoConflicts = "No conflicting software found.";
                    AboutText = "Torvi is an open-source, driver-free local proxy for getting around DPI-based blocking. It collects no data and does not route your connections through third-party servers.";
                    License = "MIT License";
                    break;
            }
        }

        static void InitMain()
        {
            switch (CultureInfo.CurrentUICulture.TwoLetterISOLanguageName)
            {
                case "tr":
                    On = "Bağlantı korunuyor"; OnSub = "Engellenen sitelere erişim etkin";
                    Off = "Koruma kapalı"; OffSub = "Başlatmak için düğmeye tıklayın";
                    Active = "Etkin bağlantı"; Data = "Aktarılan veri"; Autostart = "Windows ile başlat";
                    Open = "Torvi'yi aç"; Exit = "Çıkış"; Enable = "Korumayı aç"; Disable = "Korumayı kapat";
                    Version = "Sürüm {0}  ·  Açık kaynak";
                    ConflictTitle = "Çakışan yazılım bulundu";
                    ConflictBody = "Torvi ile çakışan aşağıdaki DPI araçları bulundu:\n\n{0}\n\nBu araçların durdurulup hizmetlerinin kaldırılmasını istiyor musunuz? Dosyaları silinmez. Bu işlem için yönetici izni istenecektir.";
                    ConflictDone = "Çakışan araçlar durduruldu ve hizmetleri kaldırıldı.";
                    ConflictFail = "Çakışan araçlar kaldırılamadı. Torvi düzgün çalışmayabilir.";
                    PortBusy = "8881 numaralı bağlantı noktası başka bir uygulama tarafından kullanılıyor. Lütfen diğer proxy uygulamalarını kapatıp yeniden deneyin.";
                    StillRunning = "Torvi arka planda çalışmaya devam ediyor.";
                    Minimize = "Simge durumuna küçült"; Close = "Kapat";
                    break;
                case "de":
                    On = "Verbindung geschützt"; OnSub = "Zugriff auf blockierte Seiten aktiv";
                    Off = "Schutz deaktiviert"; OffSub = "Zum Starten auf die Schaltfläche klicken";
                    Active = "Aktive Verbindungen"; Data = "Übertragene Daten"; Autostart = "Mit Windows starten";
                    Open = "Torvi öffnen"; Exit = "Beenden"; Enable = "Schutz aktivieren"; Disable = "Schutz deaktivieren";
                    Version = "Version {0}  ·  Open Source";
                    ConflictTitle = "Konflikt mit anderer Software";
                    ConflictBody = "Folgende DPI-Tools stehen in Konflikt mit Torvi:\n\n{0}\n\nSollen sie beendet und ihre Dienste entfernt werden? Dateien werden nicht gelöscht. Dafür sind Administratorrechte erforderlich.";
                    ConflictDone = "Die betroffenen Tools wurden beendet und ihre Dienste entfernt.";
                    ConflictFail = "Die Tools konnten nicht entfernt werden. Torvi funktioniert möglicherweise nicht richtig.";
                    PortBusy = "Port 8881 wird von einer anderen Anwendung verwendet. Bitte schließen Sie andere Proxy-Programme und versuchen Sie es erneut.";
                    StillRunning = "Torvi läuft im Hintergrund weiter.";
                    Minimize = "Minimieren"; Close = "Schließen";
                    break;
                case "fr":
                    On = "Connexion protégée"; OnSub = "Accès aux sites bloqués activé";
                    Off = "Protection désactivée"; OffSub = "Cliquez sur le bouton pour démarrer";
                    Active = "Connexions actives"; Data = "Données transférées"; Autostart = "Démarrer avec Windows";
                    Open = "Ouvrir Torvi"; Exit = "Quitter"; Enable = "Activer la protection"; Disable = "Désactiver la protection";
                    Version = "Version {0}  ·  Open source";
                    ConflictTitle = "Logiciel en conflit détecté";
                    ConflictBody = "Les outils DPI suivants sont en conflit avec Torvi :\n\n{0}\n\nVoulez-vous les arrêter et supprimer leurs services ? Leurs fichiers ne seront pas supprimés. Des droits d'administrateur seront demandés.";
                    ConflictDone = "Les outils en conflit ont été arrêtés et leurs services supprimés.";
                    ConflictFail = "Impossible de supprimer les outils en conflit. Torvi risque de ne pas fonctionner correctement.";
                    PortBusy = "Le port 8881 est utilisé par une autre application. Fermez les autres proxys puis réessayez.";
                    StillRunning = "Torvi continue de fonctionner en arrière-plan.";
                    Minimize = "Réduire"; Close = "Fermer";
                    break;
                case "es":
                    On = "Conexión protegida"; OnSub = "Acceso a sitios bloqueados activo";
                    Off = "Protección desactivada"; OffSub = "Haga clic en el botón para iniciar";
                    Active = "Conexiones activas"; Data = "Datos transferidos"; Autostart = "Iniciar con Windows";
                    Open = "Abrir Torvi"; Exit = "Salir"; Enable = "Activar protección"; Disable = "Desactivar protección";
                    Version = "Versión {0}  ·  Código abierto";
                    ConflictTitle = "Software en conflicto detectado";
                    ConflictBody = "Las siguientes herramientas DPI entran en conflicto con Torvi:\n\n{0}\n\n¿Desea detenerlas y eliminar sus servicios? Sus archivos no se borrarán. Se solicitarán permisos de administrador.";
                    ConflictDone = "Las herramientas en conflicto se detuvieron y sus servicios se eliminaron.";
                    ConflictFail = "No se pudieron eliminar las herramientas en conflicto. Torvi podría no funcionar correctamente.";
                    PortBusy = "El puerto 8881 está en uso por otra aplicación. Cierre otros proxys e inténtelo de nuevo.";
                    StillRunning = "Torvi sigue ejecutándose en segundo plano.";
                    Minimize = "Minimizar"; Close = "Cerrar";
                    break;
                case "ru":
                    On = "Соединение защищено"; OnSub = "Доступ к заблокированным сайтам открыт";
                    Off = "Защита выключена"; OffSub = "Нажмите кнопку, чтобы начать";
                    Active = "Активные соединения"; Data = "Передано данных"; Autostart = "Запускать вместе с Windows";
                    Open = "Открыть Torvi"; Exit = "Выход"; Enable = "Включить защиту"; Disable = "Выключить защиту";
                    Version = "Версия {0}  ·  Открытый исходный код";
                    ConflictTitle = "Обнаружено конфликтующее ПО";
                    ConflictBody = "Следующие DPI-инструменты конфликтуют с Torvi:\n\n{0}\n\nОстановить их и удалить их службы? Файлы удалены не будут. Потребуются права администратора.";
                    ConflictDone = "Конфликтующие инструменты остановлены, их службы удалены.";
                    ConflictFail = "Не удалось удалить конфликтующие инструменты. Torvi может работать некорректно.";
                    PortBusy = "Порт 8881 занят другим приложением. Закройте другие прокси и повторите попытку.";
                    StillRunning = "Torvi продолжает работать в фоновом режиме.";
                    Minimize = "Свернуть"; Close = "Закрыть";
                    break;
                case "az":
                    On = "Bağlantı qorunur"; OnSub = "Bloklanmış saytlara giriş aktivdir";
                    Off = "Qoruma söndürülüb"; OffSub = "Başlamaq üçün düyməyə klikləyin";
                    Active = "Aktiv bağlantılar"; Data = "Ötürülən məlumat"; Autostart = "Windows ilə başlat";
                    Open = "Torvi-nu aç"; Exit = "Çıxış"; Enable = "Qorumanı yandır"; Disable = "Qorumanı söndür";
                    Version = "Versiya {0}  ·  Açıq mənbə";
                    ConflictTitle = "Uyğunsuz proqram tapıldı";
                    ConflictBody = "Torvi ilə toqquşan aşağıdakı DPI alətləri tapıldı:\n\n{0}\n\nOnlar dayandırılsın və xidmətləri silinsin? Faylları silinməyəcək. Administrator icazəsi tələb olunacaq.";
                    ConflictDone = "Toqquşan alətlər dayandırıldı və xidmətləri silindi.";
                    ConflictFail = "Toqquşan alətlər silinə bilmədi. Torvi düzgün işləməyə bilər.";
                    PortBusy = "8881 portu başqa proqram tərəfindən istifadə olunur. Digər proxy proqramlarını bağlayıb yenidən cəhd edin.";
                    StillRunning = "Torvi arxa planda işləməyə davam edir.";
                    Minimize = "Kiçilt"; Close = "Bağla";
                    break;
                default:
                    On = "Connection protected"; OnSub = "Access to blocked sites is enabled";
                    Off = "Protection is off"; OffSub = "Click the button to start";
                    Active = "Active connections"; Data = "Data transferred"; Autostart = "Start with Windows";
                    Open = "Open Torvi"; Exit = "Exit"; Enable = "Turn protection on"; Disable = "Turn protection off";
                    Version = "Version {0}  ·  Open source";
                    ConflictTitle = "Conflicting software found";
                    ConflictBody = "The following DPI tools conflict with Torvi:\n\n{0}\n\nDo you want to stop them and remove their services? Their files will not be deleted. Administrator permission will be requested.";
                    ConflictDone = "The conflicting tools were stopped and their services removed.";
                    ConflictFail = "The conflicting tools could not be removed. Torvi may not work correctly.";
                    PortBusy = "Port 8881 is in use by another application. Please close other proxy programs and try again.";
                    StillRunning = "Torvi is still running in the background.";
                    Minimize = "Minimize"; Close = "Close";
                    break;
            }
        }
    }
}
