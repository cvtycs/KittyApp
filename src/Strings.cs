using System.Windows;

namespace BowCursor
{
    // Catalog data lives across language switches. Resolve its captions only for display.
    internal readonly struct Phrase
    {
        public readonly string Russian, English;
        public Phrase(string ru, string en) { Russian = ru; English = en; }
        public string Text => AppLanguage.Pick(Russian, English);
        public static implicit operator Phrase(string text) => new Phrase(text, text);
    }

    internal static class Strings
    {
        // DailySchedule
        internal static string ScheduleConflict => AppLanguage.Pick("В планировщике уже есть другое задание с таким именем. Оно сохранено.", "A different task already uses this name. It was left unchanged.");
        internal static string ScheduleDisabled => AppLanguage.Pick("Проверка обновлений отключена в планировщике Windows.", "Update checks are disabled in Windows Task Scheduler.");
        internal static string OpenAsUser => AppLanguage.Pick("Откройте приложение без прав администратора.", "Open the app without administrator privileges.");
        internal static string DailyTask => AppLanguage.Pick("Ежедневная проверка новых версий KittyApp на GitHub. Отключается в разделе «Обновления».", "Check GitHub for KittyApp updates daily. You can turn this off in Updates.");

        // Releases
        internal static string CloseInstalled => AppLanguage.Pick("Эта сборка отличается от релиза на GitHub. Отключите помощника, закройте KittyApp и запустите скачанный с GitHub файл KittyApp.exe. В нём повторите проверку обновлений.", "This build differs from the GitHub release. Turn off the companion, close KittyApp and run the KittyApp.exe downloaded from GitHub. Then check for updates again.");
        internal static string UnverifiedRelease => AppLanguage.Pick("Не удалось подтвердить источник и версию релиза.", "Could not verify the release source and version.");
        internal static string MissingReleaseFile => AppLanguage.Pick("В релизе нет проверяемого файла KittyApp.exe.", "This release does not contain a verifiable KittyApp.exe.");
        internal static string UnknownUpdateUrl => AppLanguage.Pick("Неизвестный адрес обновления.", "Unrecognized update address.");
        internal static string UpdateTooLarge => AppLanguage.Pick("Слишком большой файл обновления.", "The update file is too large.");
        internal static string UpdateSizeExceeded => AppLanguage.Pick("Превышен размер файла обновления.", "The download exceeded the update size limit.");
        internal static string TooManyRedirects => AppLanguage.Pick("Слишком много перенаправлений.", "Too many redirects.");
        internal static string ReopenInstaller => AppLanguage.Pick("Не удалось проверить установленную копию KittyApp. Откройте установщик заново.", "Could not verify the installed copy of KittyApp. Reopen the installer.");
        internal static string AlreadyChecking => AppLanguage.Pick("Проверка уже запущена в другом окне.", "Another window is already checking for updates.");
        internal static string NoReleases => AppLanguage.Pick("Пока нет опубликованных версий на GitHub.", "No releases have been published on GitHub yet.");

        // UpdateNotice
        internal static string Restart => AppLanguage.Pick("Перезапустить", "Restart");
        internal static string RetryLaunch => AppLanguage.Pick("Повторите запуск чуть позже", "Try restarting again later");
        internal static string CheckAgain => AppLanguage.Pick("Проверьте обновления в KittyApp ещё раз.", "Check for updates in KittyApp again.");

        // UpdatesPanel
        internal static string SchedulerUnavailable => AppLanguage.Pick("Планировщик недоступен. Проверка продолжит работать при открытии хаба.", "Task Scheduler is unavailable. KittyApp will still check for updates when you open it.");
        internal static string TaskRemovalFailed => AppLanguage.Pick("Проверка отключена, но задачу планировщика удалить не удалось.", "Update checks are off, but KittyApp could not remove the scheduled task.");
        internal static string Updates => AppLanguage.Pick("Обновления", "Updates");
        internal static string SearchingUpdates => AppLanguage.Pick("Ищем обновления на GitHub…", "Checking GitHub for updates…");
        internal static string Version => AppLanguage.Pick("Версия ", "Version ");
        internal static string VersionReady => AppLanguage.Pick(" установлена и готова к запуску.", " is installed and ready to open.");
        internal static string UpdateSource => AppLanguage.Pick("Источник обновлений — cvtycs/KittyApp", "Updates from cvtycs/KittyApp");
        internal static string LastChecked => AppLanguage.Pick("Последняя проверка ", "Last checked ");
        internal static string DateFormat => AppLanguage.Pick("dd.MM.yyyy в HH:mm", "yyyy-MM-dd HH:mm");
        internal static string Checking => AppLanguage.Pick("Проверяю…", "Checking…");
        internal static string RestartApp => AppLanguage.Pick("Перезапустить KittyApp", "Restart KittyApp");
        internal static string InstallGitHub => AppLanguage.Pick("Установить сборку GitHub", "Install GitHub build");
        internal static string CheckNow => AppLanguage.Pick("Проверить сейчас", "Check now");
        internal static string UserUpdates => AppLanguage.Pick("Для обновления откройте приложение без прав администратора.", "Open KittyApp without administrator privileges to update.");
        internal static string RepairOffer => AppLanguage.Pick("Номер версии совпадает, но сборка на GitHub отличается. Можно заменить установленную копию, сохранив настройки.", "The GitHub build has the same version number but different contents. You can replace your installed copy and keep your settings.");
        internal static string UpToDate => AppLanguage.Pick("У вас последняя версия. Проверено ", "You’re up to date. Last checked ");
        internal static string UpdateUnavailable => AppLanguage.Pick("Обновление недоступно. Проверьте подключение и повторите позже.", "Updates are unavailable. Check your connection and try again later.");

        // UpdateStore
        internal static string VerifyVersion => AppLanguage.Pick("Ошибка проверки установленной версии.", "Could not verify the installed version.");
        internal static string ChecksumMismatch => AppLanguage.Pick("Контрольная сумма обновления не совпала. Текущая версия сохранена.", "The update checksum did not match. Your current version was kept.");
        internal static string InstalledChanged => AppLanguage.Pick("Установленная версия изменилась. Проверьте обновления ещё раз.", "The installed version changed. Check for updates again.");
        internal static string VersionMismatch => AppLanguage.Pick("Версия EXE не совпала с тегом GitHub.", "The EXE version does not match the GitHub tag.");
        internal static string VerifyCopy => AppLanguage.Pick("Не удалось проверить установленную копию KittyApp.", "Could not verify the installed copy of KittyApp.");

        // App
        internal static string DecorTitle => AppLanguage.Pick("Оформление KittyApp", "KittyApp decorations");

        // Appearance
        internal static string SaveLookFailed => AppLanguage.Pick("Не удалось сохранить оформление окна.", "Could not save the window appearance.");

        // AppearanceOptions
        internal static readonly Phrase Graphite = new Phrase("Графит", "Graphite");
        internal static readonly Phrase Black = new Phrase("Чёрный", "Black");
        internal static readonly Phrase Midnight = new Phrase("Полночь", "Midnight");
        internal static readonly Phrase Sunset = new Phrase("Закат", "Sunset");
        internal static readonly Phrase Taiga = new Phrase("Тайга", "Taiga");
        internal static readonly Phrase Lilac = new Phrase("Сирень", "Lilac");
        internal static readonly Phrase Cherry = new Phrase("Вишня", "Cherry");
        internal static readonly Phrase Coral = new Phrase("Коралл", "Coral");
        internal static string ImageFileLimit => AppLanguage.Pick("Выберите изображение до 16 МБ.", "Choose an image up to 16 MB.");
        internal static string ImagePixelLimit => AppLanguage.Pick("Выберите изображение до 32 мегапикселей.", "Choose an image up to 32 megapixels.");
        internal static string ImageFormat => AppLanguage.Pick("Выберите изображение PNG, JPG или BMP.", "Choose a PNG, JPG or BMP image.");

        // AppearanceStudio
        internal static string PictureUnreadable => AppLanguage.Pick("Не удалось открыть сохранённый фон. Выберите изображение заново.", "Could not open your saved background. Choose the image again.");
        internal static string AppearanceRestored => AppLanguage.Pick("Исходное оформление восстановлено.", "Original appearance restored.");
        internal static string ChooseBackground => AppLanguage.Pick("Выбрать фон KittyApp", "Choose a KittyApp background");
        internal static string ImageFilter => AppLanguage.Pick("Изображения (*.jpg, *.jpeg, *.png, *.bmp)|*.jpg;*.jpeg;*.png;*.bmp", "Images (*.jpg, *.jpeg, *.png, *.bmp)|*.jpg;*.jpeg;*.png;*.bmp");
        internal static string DropOneImage => AppLanguage.Pick("Перетащите одно изображение.", "Drop one image at a time.");
        internal static string ThemeColor => AppLanguage.Pick("Цвет темы", "Theme color");
        internal static string PictureAccessDenied => AppLanguage.Pick("Нет доступа к файлу или папке с настройками.", "Cannot access the file or settings folder.");
        internal static string PictureFailed => AppLanguage.Pick("Не удалось загрузить фон. Выберите другой PNG, JPG или BMP.", "Could not load the background. Choose another PNG, JPG or BMP.");
        internal static string CopyOneImage => AppLanguage.Pick("Скопируйте одно изображение или файл.", "Copy a single image or file.");

        // Catalog
        internal static readonly Phrase Strawberry = new Phrase("Клубника", "Strawberry");
        internal static readonly Phrase Peach = new Phrase("Персик", "Peach");
        internal static readonly Phrase Mint = new Phrase("Мята", "Mint");
        internal static readonly Phrase Sky = new Phrase("Небо", "Sky");

        // Cleanup
        internal static string CleanupAsUser => AppLanguage.Pick("Откройте KittyApp без прав администратора и повторите очистку.", "Open KittyApp without administrator privileges and try clearing the data again.");
        internal static string CleanupNoBackup => AppLanguage.Pick("Иконки KittyApp ещё используются, а копия прежних иконок не найдена. Файлы сохранены.", "KittyApp icons are still in use and the original backup is missing. Your files were kept.");
        internal static string ChangeCursorScheme => AppLanguage.Pick("Сначала выберите другую схему курсоров в параметрах мыши Windows.", "First choose another pointer scheme in Windows mouse settings.");
        internal static string RedirectedProfile => AppLanguage.Pick("Путь к данным KittyApp перенаправлен. Очистка остановлена.", "The KittyApp data folder is redirected. Cleanup stopped.");
        internal static string IncompleteRestore => AppLanguage.Pick("Не удалось восстановить всё оформление Windows. Копии сохранены.", "Could not restore all Windows settings. Your backups were kept.");

        // Companion
        internal static string FolderUnavailable => AppLanguage.Pick("Эта папка недоступна.", "This folder is unavailable.");

        // CompanionArt
        internal static string CompanionMenu => AppLanguage.Pick("Меню KittyApp", "KittyApp menu");
        internal static string CompanionHint => AppLanguage.Pick("KittyApp · Нажмите для быстрого доступа", "KittyApp · Click for quick access");
        internal static string Minimize => AppLanguage.Pick("Свернуть", "Minimize");
        internal static string OpenKittyApp => AppLanguage.Pick("Открыть KittyApp", "Open KittyApp");
        internal static readonly Phrase Documents = new Phrase("Документы", "Documents");
        internal static readonly Phrase Pictures = new Phrase("Изображения", "Pictures");
        internal static string MoveToCorner => AppLanguage.Pick("Переместить в угол", "Move to a corner");
        internal static string HideUntilSwitch => AppLanguage.Pick("Скрыть до смены окна", "Hide until you switch");
        internal static string DisableDecor => AppLanguage.Pick("Выключить оформление", "Turn off decorations");

        // CompanionStartup
        internal static string DecorNotStarted => AppLanguage.Pick("Помощник не запустился. Откройте настройки KittyApp и выберите «Панель задач».", "The companion did not start. Open KittyApp settings and choose Taskbar.");
        internal static string DecorNotSaved => AppLanguage.Pick("Не удалось сохранить запуск декора при входе в Windows. Повторите попытку в настройках KittyApp.", "Could not save your sign-in preference. Try again in KittyApp settings.");
        internal static string DecorDisabled => AppLanguage.Pick("Автозагрузка KittyApp отключена в Windows. Откройте настройки KittyApp → Панель задач.", "KittyApp startup is off in Windows. Open KittyApp settings → Taskbar.");
        internal static string DecorPolicy => AppLanguage.Pick("Политика Windows ограничивает запуск приложений при входе.", "Windows policy restricts apps from starting at sign-in.");
        internal static string DecorCheck => AppLanguage.Pick("Не удалось проверить автозагрузку. Проверьте KittyApp в параметрах автозагрузки Windows.", "Could not check startup. Look for KittyApp in Windows Startup apps.");
        internal static string DecorStopped => AppLanguage.Pick("Помощник не запущен", "Companion is stopped");
        internal static string DecorStoppedHint => AppLanguage.Pick("Выбор сохранён. Нажмите «Восстановить декор», чтобы вернуть узор на панель задач.", "Your selection is saved. Choose Restore decorations to bring back the pattern on the taskbar.");
        internal static string DecorOff => AppLanguage.Pick("Декор выключен", "Decorations are off");
        internal static string PatternOff => AppLanguage.Pick("Узор выключен", "The pattern is off");
        internal static string OtherIconsOff => AppLanguage.Pick("Для замены значков отметьте «Панель задач · другие приложения» при применении темы.", "To change app icons, select “Taskbar · Other apps” when applying a theme.");
        internal static string OtherIconsSelected(string label) => AppLanguage.Pick("Для значков других приложений выбран набор «" + label + "».", "You chose " + label + " for other app icons.");
        internal static string DecorOffHint => AppLanguage.Pick("Добавьте узор из выбранного набора на панель задач. Значки, курсоры и другие части темы сохранятся.", "Add the pattern from the selected pack to your taskbar. Your icons, cursors and other theme choices will stay the same.");
        internal static string DecorOn => AppLanguage.Pick("Декор на панели задач", "Taskbar decorations are on");
        internal static string DecorOnHint => AppLanguage.Pick("Узор скрывается только на мониторе, где приложение открыто на весь экран. Если узор не вернулся, обновите декор.", "A full-screen app hides the pattern on its display. If the pattern doesn’t come back, refresh the decorations.");
        internal static string DecorPending => AppLanguage.Pick("Помощник запущен", "Companion is running");
        internal static string DecorWaiting => AppLanguage.Pick("Жду появления панели задач. Когда Проводник будет готов, декор появится автоматически.", "Waiting for the taskbar. Decorations will appear when File Explorer is ready.");
        internal static string DecorFullscreen => AppLanguage.Pick("Декор вернётся на этот экран при выходе из полноэкранного режима.", "Decorations will return to this display when you leave full screen.");
        internal static string DecorHidden => AppLanguage.Pick("Панель задач скрыта. Наведите на неё указатель, чтобы увидеть декор.", "The taskbar is hidden. Move the pointer over it to see the decorations.");
        internal static string DecorContrast => AppLanguage.Pick("Декор приостановлен, пока включена контрастная тема Windows.", "Decorations are paused while a Windows contrast theme is active.");
        internal static string DecorRetry => AppLanguage.Pick("Восстанавливаю декор после изменения экрана или панели задач.", "Restoring decorations after a display or taskbar change.");
        internal static string DecorStarting => AppLanguage.Pick("Проверяю состояние панели задач…", "Checking the taskbar…");
        internal static string DecorStalled => AppLanguage.Pick("Помощник не отвечает. Если это сообщение не исчезнет, выйдите из Windows и войдите снова.", "The companion is not responding. If this message stays here, sign out of Windows and back in.");
        internal static string DecorEnable => AppLanguage.Pick("Включить и запускать при входе", "Turn on and start at sign-in");
        internal static string DecorRestore => AppLanguage.Pick("Восстановить декор", "Restore decorations");
        internal static string DecorRefresh => AppLanguage.Pick("Обновить декор", "Refresh decorations");
        internal static string DecorLogin => AppLanguage.Pick("Запуск при входе в Windows включён.", "Start at Windows sign-in is on.");
        internal static string DecorWindows => AppLanguage.Pick("Включите KittyApp в автозагрузке Windows, затем вернитесь сюда и восстановите декор.", "Turn on KittyApp in Windows Startup apps, then come back here to restore decorations.");
        internal static string OpenAppFailed => AppLanguage.Pick("Не удалось открыть KittyApp.", "Could not open KittyApp.");
        internal static string StartupConflict => AppLanguage.Pick("Название KittyApp в автозагрузке уже занято. Эта запись сохранена.", "Another startup entry already uses the name KittyApp. It was left unchanged.");
        internal static string AppPathTooLong => AppLanguage.Pick("Путь к приложению слишком длинный для автозагрузки.", "The application path is too long for startup.");
        internal static string StartupPathTooLong => AppLanguage.Pick("Слишком длинный путь для автозагрузки.", "The startup path is too long.");
        internal static string CloseCompanion => AppLanguage.Pick("Закройте помощника KittyApp на рабочем столе и повторите попытку.", "Close the KittyApp desktop companion and try again.");

        // CompanionWindow
        internal static string CompanionInput => AppLanguage.Pick("Не удалось включить оформление без перехвата ввода.", "Could not show decorations without intercepting input.");

        // CursorFiles
        internal static string WindowsOpenFailed => AppLanguage.Pick("Windows не удалось открыть ", "Windows could not open ");

        // Hub
        internal static string Catalog => AppLanguage.Pick("Каталог", "Catalog");
        internal static string Icons => AppLanguage.Pick("Иконки", "Icons");
        internal static string Themes => AppLanguage.Pick("Темы", "Themes");
        internal static string Theme => AppLanguage.Pick("Тема", "Theme");
        internal static readonly Phrase Cursors = new Phrase("Курсоры", "Cursors");
        internal static string SaveFavoritesFailed => AppLanguage.Pick("Не удалось записать избранное", "Could not save favorites");
        internal static string Favorites => AppLanguage.Pick("Избранное", "Favorites");
        internal static string Collections => AppLanguage.Pick("Коллекции", "Collections");
        internal static string ThemePacks => AppLanguage.Pick("Темы оформления", "Themes");
        internal static string IconPacks => AppLanguage.Pick("Наборы иконок", "Icon packs");
        internal static string CursorPacks => AppLanguage.Pick("Наборы курсоров", "Cursor packs");
        internal static string PickTheme => AppLanguage.Pick("Выберите цвет и части оформления", "Choose a color and what to customize");
        internal static string PickParts => AppLanguage.Pick("Выберите части оформления", "Choose what to customize");
        internal static string PickPack => AppLanguage.Pick("Выберите цвет набора", "Choose a color for this pack");
        internal static string FixedPack => AppLanguage.Pick("Палитра набора", "Pack color");
        internal static string SaveFavoriteHint => AppLanguage.Pick("Нажмите на сердечко, чтобы сохранить коллекцию", "Click the heart to save a collection");
        internal static string NoResults => AppLanguage.Pick("Ничего не найдено", "No results");
        internal static string CustomizeTheme => AppLanguage.Pick("Настроить тему", "Customize theme");
        internal static string ChooseColor => AppLanguage.Pick("Выбрать цвет", "Choose color");
        internal static string RemoveFavorite => AppLanguage.Pick("Убрать из избранного", "Remove from favorites");
        internal static string AddFavorite => AppLanguage.Pick("В избранное", "Add to favorites");

        // IconArt
        internal static readonly Phrase ThisPC = new Phrase("Этот компьютер", "This PC");
        internal static readonly Phrase EmptyBin = new Phrase("Пустая корзина", "Empty bin");
        internal static readonly Phrase FullBin = new Phrase("Полная корзина", "Full bin");
        internal static readonly Phrase User = new Phrase("Пользователь", "User");
        internal static readonly Phrase Network = new Phrase("Сеть", "Network");
        internal static readonly Phrase ControlPanel = new Phrase("Панель управления", "Control Panel");
        internal static readonly Phrase Explorer = new Phrase("Проводник", "File Explorer");
        internal static readonly Phrase Folder = new Phrase("Папка", "Folder");
        internal static readonly Phrase Downloads = new Phrase("Загрузки", "Downloads");
        internal static readonly Phrase Music = new Phrase("Музыка", "Music");
        internal static readonly Phrase Videos = new Phrase("Видео", "Videos");
        internal static readonly Phrase Desktop = new Phrase("Рабочий стол", "Desktop");
        internal static readonly Phrase WindowsSettings = new Phrase("Параметры", "Settings");
        internal static readonly Phrase Terminal = new Phrase("Терминал", "Terminal");
        internal static readonly Phrase Notepad = new Phrase("Блокнот", "Notepad");
        internal static readonly Phrase Calculator = new Phrase("Калькулятор", "Calculator");
        internal static readonly Phrase Mail = new Phrase("Почта", "Mail");
        internal static readonly Phrase Clock = new Phrase("Часы", "Clock");
        internal static readonly Phrase Apps = new Phrase("Приложения", "Apps");

        // IconFolderMetadata
        internal static string ReadDesktopIni => AppLanguage.Pick("Не удалось прочитать desktop.ini.", "Could not read desktop.ini.");
        internal static string IconSectionMissing => AppLanguage.Pick("Не найдена секция значка в desktop.ini.", "The icon section is missing from desktop.ini.");
        internal static string DesktopIniAccess => AppLanguage.Pick("Нет доступа к desktop.ini.", "Cannot access desktop.ini.");

        // IconManager
        internal static string IconCacheUnavailable => AppLanguage.Pick("Недоступна локальная папка иконок.", "The local icon folder is unavailable.");
        internal static string IconBackupCorrupt => AppLanguage.Pick("Копия прежних иконок повреждена. Изменения отменены.", "The original icon backup is damaged. Changes were canceled.");
        internal static string UnknownValueType => AppLanguage.Pick("Неизвестный тип значения ", "Unknown value type for ");
        internal static string AccessDenied => AppLanguage.Pick("Нет доступа к ", "Cannot access ");
        internal static string FolderAccess => AppLanguage.Pick("Недоступна папка ", "Cannot access the folder ");
        internal static string InstallerLink => AppLanguage.Pick("Ярлык установщика Windows оставлен без изменений.", "The Windows Installer shortcut was left unchanged.");
        internal static string ShortcutRedirect => AppLanguage.Pick("Windows меняет назначение ярлыка вместе с иконкой.", "Windows would also change this shortcut’s target.");
        internal static string ShortcutSave => AppLanguage.Pick("Windows не сохранила выбранную иконку ярлыка.", "Windows did not save the selected shortcut icon.");

        // IconManagerChanges
        internal static string IconSavePath => AppLanguage.Pick("Недоступен путь для сохранения иконок.", "The icon destination is unavailable.");
        internal static string IconFolderUnavailable => AppLanguage.Pick("Недоступна папка иконок.", "The icon folder is unavailable.");
        internal static string IconFileMissing => AppLanguage.Pick("Нет файла иконки ", "Missing icon file ");
        internal static string IconCorrupt => AppLanguage.Pick("Повреждена иконка ", "Damaged icon file ");

        // Installation
        internal static string InstallBusy => AppLanguage.Pick("Закройте все окна KittyApp и повторите попытку после завершения проверки обновлений.", "Close all KittyApp windows and try again after the update check finishes.");
        internal static string InstallRetry => AppLanguage.Pick("Закройте другие окна KittyApp и дождитесь завершения проверки обновлений.", "Close other KittyApp windows and wait for the update check to finish.");
        internal static string ReopenInstalled => AppLanguage.Pick("Откройте установленную версию KittyApp заново и повторите очистку.", "Reopen the installed version of KittyApp and try clearing the data again.");
        internal static string InstallTitle => AppLanguage.Pick("Установка KittyApp", "Install KittyApp");
        internal static string InstallConflict => AppLanguage.Pick("Имя KittyApp уже используется другой установкой в Windows.", "Another installation already uses the name KittyApp in Windows.");
        internal static string InstallationMissing => AppLanguage.Pick("Не найдена установленная копия KittyApp.", "Could not find the installed copy of KittyApp.");
        internal static string UninstallAsUser => AppLanguage.Pick("Откройте «Установленные приложения» Windows и запустите удаление KittyApp из своей учётной записи.", "Open Installed apps in Windows and uninstall KittyApp from your own account.");
        internal static string UninstallTitle => AppLanguage.Pick("Удаление KittyApp", "Uninstall KittyApp");

        // InstallationDialog
        internal static string ConfirmUninstall => AppLanguage.Pick("Удалить приложение и вернуть оформление?", "Uninstall KittyApp and restore your settings?");
        internal static string UninstallSummary => AppLanguage.Pick("KittyApp восстановит курсоры и значки из резервных копий, затем удалит локальные версии, ярлыки, настройки и задание обновления.", "KittyApp will restore cursors and icons from backups, then remove local versions, shortcuts, settings and the scheduled update task.");
        internal static string KeepDownloads => AppLanguage.Pick("Скачанный файл и экспортированные архивы останутся у вас.", "Your downloaded file and exported archives will stay on this computer.");
        internal static string ConfirmInstall => AppLanguage.Pick("Установить для вашей учётной записи?", "Install for your account?");
        internal static string InstallSummary => AppLanguage.Pick("Ярлыки появятся на рабочем столе и в меню «Пуск». Курсоры и значки изменятся только по вашему выбору.", "KittyApp will add shortcuts to your desktop and Start menu. You choose when to change cursors and icons.");
        internal static string InstallFolder => AppLanguage.Pick("Папка установки", "Installation folder");

        // MachineFolders
        internal static string FolderReadFailed => AppLanguage.Pick("Не удалось прочитать прежний значок папок. Настройки сохранены.", "Could not read the previous folder icon. Your settings were kept.");
        internal static string SystemIconsUnavailable => AppLanguage.Pick("Недоступна папка значков.", "The system icon folder is unavailable.");
        internal static string RestoreOtherAccount => AppLanguage.Pick("Значки изменены из другой учётной записи. Сначала верните прежние значки в ней.", "Another account changed the icons. Restore them from that account first.");
        internal static string OtherAccount => AppLanguage.Pick("Значок изменён из другой учётной записи.", "Another account changed the icon.");
        internal static string OriginalIconsMissing => AppLanguage.Pick("Не найдена копия исходных значков. Параметры Windows оставлены без изменений.", "The original icon backup is missing. Windows settings were left unchanged.");
        internal static string IconChangedOutside => AppLanguage.Pick("Значок изменён вне KittyApp. Сначала нажмите «Вернуть прежние», затем выберите цвет.", "The icon was changed outside KittyApp. Select Restore first, then choose a color.");
        internal static string IconReplaced => AppLanguage.Pick("На месте значка найден другой файл. Он оставлен без изменений.", "A different file was found in place of the icon. It was left unchanged.");
        internal static string IconChanged => AppLanguage.Pick("Значок изменился. Повторите операцию.", "The icon changed. Try again.");

        // MainWindow
        internal static readonly Phrase Help = new Phrase("Справка", "Help");
        internal static string Settings => AppLanguage.Pick("Настройки", "Settings");
        internal static string CollapseMenu => AppLanguage.Pick("Свернуть меню", "Collapse menu");
        internal static string TryCursor => AppLanguage.Pick("Наведите на курсор, чтобы примерить", "Hover over a cursor to try it");
        internal static string ApplyTheme => AppLanguage.Pick("Применить тему", "Apply theme");
        internal static string Cancel => AppLanguage.Pick("Отмена", "Cancel");
        internal static string TryArea => AppLanguage.Pick("Наведите мышь на поле для примерки.", "Hover over the preview area to try the cursor.");

        // Motion
        internal static string ExpandMenu => AppLanguage.Pick("Развернуть меню", "Expand menu");

        // Preview
        internal static string PreviewDisabled => AppLanguage.Pick("В тестовой сборке оформление Windows не меняется.", "This preview does not change Windows settings.");
        internal static string Preview => AppLanguage.Pick("Тест", "Preview");
        internal static string PreviewProfile => AppLanguage.Pick("Тестовый профиль", "Preview profile");
        internal static string PreviewBuild => AppLanguage.Pick("KittyApp · тестовая сборка", "KittyApp · Preview build");
        internal static string PreviewUpdates => AppLanguage.Pick("Проверка обновлений отключена. Установленная версия работает отдельно.", "Updates are off. Your installed version runs separately.");

        // RegistrySnapshot
        internal static string UnknownSetting => AppLanguage.Pick("Неизвестный тип настройки Windows «", "Unknown Windows setting type “");
        internal static string ChangesCanceled => AppLanguage.Pick("». Изменения отменены.", "”. Changes were canceled.");
        internal static string BackupCorrupt => AppLanguage.Pick("Резервная копия повреждена. Настройки Windows оставлены без изменений.", "The backup is damaged. Windows settings were left unchanged.");

        // Roles
        internal static readonly Phrase Normal = new Phrase("Обычный", "Normal");
        internal static readonly Phrase NormalSelect = new Phrase("Основной указатель", "Normal select");
        internal static readonly Phrase HelpSelect = new Phrase("Выбор объекта для справки", "Help select");
        internal static readonly Phrase BackgroundMode = new Phrase("Фоновый режим", "Background");
        internal static readonly Phrase Working = new Phrase("Работа в фоновом режиме", "Working in background");
        internal static readonly Phrase Wait = new Phrase("Ожидание", "Busy");
        internal static readonly Phrase Busy = new Phrase("Программа занята", "Application busy");
        internal static readonly Phrase Precision = new Phrase("Точный выбор", "Precision");
        internal static readonly Phrase PrecisionSelect = new Phrase("Точное выделение", "Precision select");
        internal static readonly Phrase Text = new Phrase("Текст", "Text");
        internal static readonly Phrase TextSelect = new Phrase("Выделение текста", "Text select");
        internal static readonly Phrase Pen = new Phrase("Перо", "Pen");
        internal static readonly Phrase Handwriting = new Phrase("Рукописный ввод", "Handwriting");
        internal static readonly Phrase Unavailable = new Phrase("Недоступно", "Unavailable");
        internal static readonly Phrase ActionUnavailable = new Phrase("Действие недоступно", "Action unavailable");
        internal static readonly Phrase Vertical = new Phrase("По вертикали", "Vertical");
        internal static readonly Phrase VerticalResize = new Phrase("Изменение высоты", "Vertical resize");
        internal static readonly Phrase Horizontal = new Phrase("По горизонтали", "Horizontal");
        internal static readonly Phrase HorizontalResize = new Phrase("Изменение ширины", "Horizontal resize");
        internal static readonly Phrase DiagonalDown = new Phrase("Диагональ ↘", "Diagonal ↘");
        internal static readonly Phrase DiagonalDownResize = new Phrase("Размер по диагонали ↘", "Diagonal resize ↘");
        internal static readonly Phrase DiagonalUp = new Phrase("Диагональ ↗", "Diagonal ↗");
        internal static readonly Phrase DiagonalUpResize = new Phrase("Размер по диагонали ↗", "Diagonal resize ↗");
        internal static readonly Phrase Move = new Phrase("Перемещение", "Move");
        internal static readonly Phrase MoveObject = new Phrase("Перемещение объекта", "Move an object");
        internal static readonly Phrase Alternate = new Phrase("Альтернатива", "Alternate");
        internal static readonly Phrase AlternateSelect = new Phrase("Альтернативный выбор", "Alternate select");
        internal static readonly Phrase Link = new Phrase("Ссылка", "Link");
        internal static readonly Phrase LinkSelect = new Phrase("Переход по ссылке", "Link select");
        internal static readonly Phrase Location = new Phrase("Место", "Location");
        internal static readonly Phrase LocationSelect = new Phrase("Выбор местоположения", "Location select");
        internal static readonly Phrase Person = new Phrase("Человек", "Person");
        internal static readonly Phrase PersonSelect = new Phrase("Выбор пользователя", "Person select");

        // SchemeManager
        internal static string CustomScheme => AppLanguage.Pick("Своя схема", "Custom scheme");
        internal static string MissingSchemeBackup => AppLanguage.Pick("Не найдена копия прежней схемы. Сначала выберите другую схему в параметрах мыши Windows.", "The previous scheme backup is missing. Choose another scheme in Windows mouse settings first.");
        internal static string CursorPathComma => AppLanguage.Pick("Windows не поддерживает запятую в пути к файлам схемы курсоров.", "Windows does not support commas in cursor scheme file paths.");
        internal static string SchemeSaveFailed => AppLanguage.Pick("Windows не сохранила все изменения схемы.", "Windows did not save all cursor scheme changes.");
        internal static string ApplyFailed => AppLanguage.Pick("Не удалось применить изменения. ", "Could not apply changes. ");
        internal static string RestoreFailed => AppLanguage.Pick("\nПри восстановлении возникла ошибка. ", "\nAn error occurred while restoring your settings. ");
        internal static string BackupKept => AppLanguage.Pick("\nКопия сохранена. Нажмите «Вернуть прежние».", "\nYour backup was kept. Select Restore.");
        internal static string ReloadCursors => AppLanguage.Pick("Windows не смогла перечитать схему курсоров.", "Windows could not reload the cursor scheme.");
        internal static string ErrorCode => AppLanguage.Pick(" Код {0}. {1}", " Code {0}. {1}");

        // ShellShortcut
        internal static string InvalidIconIndex => AppLanguage.Pick("Некорректный индекс иконки.", "Invalid icon index.");

        // ThemeActions
        internal static readonly Phrase AllPointers = new Phrase("Все 17 указателей", "All 17 pointers");
        internal static readonly Phrase SystemIcons = new Phrase("Системные значки", "System icons");
        internal static readonly Phrase Folders = new Phrase("Папки", "Folders");
        internal static readonly Phrase FolderTypes = new Phrase("Обычные и личные", "Standard & personal");
        internal static readonly Phrase Shortcuts = new Phrase("Ярлыки", "Shortcuts");
        internal static readonly Phrase PickApps = new Phrase("Выбор приложений", "Choose apps");
        internal static readonly Phrase WindowDecor = new Phrase("Рамка и помощник", "Frame and companion");
        internal static readonly Phrase Taskbar = new Phrase("Панель задач", "Taskbar");
        internal static readonly Phrase ShortcutsTrim = new Phrase("Ярлыки и узор", "Shortcuts and trim");
        internal static string SaveSelectionFailed => AppLanguage.Pick("Не удалось запомнить выбор", "Could not save your selection");
        internal static string SelectionFailedHint => AppLanguage.Pick("Изменения в Windows уже внесены. Список для следующего запуска сохранить не удалось.\n", "The Windows changes are in place, but KittyApp could not save the list for next time.\n");
        internal static string ChooseParts => AppLanguage.Pick("Что изменить", "What to change");
        internal static string Of => AppLanguage.Pick(" из ", " of ");
        internal static string Selected => AppLanguage.Pick(" · выбрано", " · selected");
        internal static string NotSelected => AppLanguage.Pick(" · не выбрано", " · not selected");
        internal static string RestoreAvailable => AppLanguage.Pick("Доступно восстановление", "Restore available");
        internal static string YourIcons => AppLanguage.Pick("Ваши иконки", "Your icons");
        internal static string OriginalWindows => AppLanguage.Pick("Исходные курсоры и значки", "Original cursors and icons");
        internal static string YourCursors => AppLanguage.Pick("Ваши курсоры", "Your cursors");
        internal static string YourIconsLower => AppLanguage.Pick("ваши иконки", "your icons");
        internal static string DecorSuffix => AppLanguage.Pick("  ·  Декор", "  ·  Decorations");
        internal static string DecorPausedSuffix => AppLanguage.Pick("  ·  Декор приостановлен", "  ·  Decorations paused");
        internal static string RestoreAll => AppLanguage.Pick("Восстановить иконки, курсоры и убрать декор", "Restore icons and cursors and remove decorations");
        internal static string RestoreIcons => AppLanguage.Pick("Восстановить только иконки", "Restore icons only");
        internal static string ApplyIcons => AppLanguage.Pick("Применить иконки", "Apply icons");
        internal static string ConfirmHint => AppLanguage.Pick("Посмотреть список изменений перед установкой", "Review changes before applying");
        internal static string UncheckFolders => AppLanguage.Pick("Снимите галочку для возврата прежнего значка на всём ПК. Windows запросит подтверждение.", "Clear this box to restore the previous folder icon for all users. Windows will ask for confirmation.");
        internal static string CheckFolders => AppLanguage.Pick("Windows запросит подтверждение после сохранения личной темы. Отмена затронет только обычные папки.", "Windows asks for confirmation after saving your theme. Canceling affects only standard folders.");
        internal static string CursorSummary => AppLanguage.Pick("  ·  17 курсоров, ", "  ·  17 cursors, ");
        internal static string IconSummary => AppLanguage.Pick("\nЗначки из списка сохранятся без помощника.", "\nThe icons in this list will stay in place without the companion.");
        internal static string ConfirmTitle => AppLanguage.Pick("Что изменится в Windows", "What will change in Windows");
        internal static string CheckIconsFailed => AppLanguage.Pick("Не удалось проверить иконки", "Could not check icons");
        internal static string CompanionOff => AppLanguage.Pick("Помощник будет отключён.", "The companion will turn off.");
        internal static string HideCompanionIcons => AppLanguage.Pick("Значки помощника будут скрыты.", "The companion’s icons will be hidden.");
        internal static string CompanionStart => AppLanguage.Pick("Помощник запустится сейчас и при входе в Windows.", "The companion will start now and when you sign in to Windows.");
        internal static string CompanionOverlay => AppLanguage.Pick(" Он рисует значки поверх кнопок, пока работает.", " It draws icons over buttons while it runs.");
        internal static string ApplyWithCompanion => AppLanguage.Pick("Применить и включить помощника", "Apply and turn on the companion");
        internal static string ApplySelected => AppLanguage.Pick("Применить выбранное", "Apply selection");
        internal static string SameFolderColor => AppLanguage.Pick("У обычных папок уже выбран этот цвет. Измените цвет или снимите галочку для восстановления.", "Standard folders already use this color. Choose another color or clear the box to restore them.");
        internal static string SelectTarget => AppLanguage.Pick("Выберите хотя бы один объект или вернитесь к набору.", "Choose at least one item or return to the pack.");
        internal static string Applying => AppLanguage.Pick("Применяю…", "Applying…");
        internal static string DecorSaved => AppLanguage.Pick("\nВыбранный декор уже сохранён. Его можно отключить в настройках KittyApp.", "\nYour decorations have been saved. You can turn them off in KittyApp settings.");
        internal static string UpdatingFolders => AppLanguage.Pick("Обновляю папки…", "Updating folders…");
        internal static string DecorFailed => AppLanguage.Pick("Не удалось изменить декор. ", "Could not change decorations. ");
        internal static string OtherChanges => AppLanguage.Pick("\nОстальные изменения применены. Их можно вернуть кнопкой «Вернуть прежние».", "\nOther changes are in place. Select Restore to undo them.");
        internal static string FolderSuccess => AppLanguage.Pick("Значок папок изменён. Если виден старый, выйдите из Windows и войдите снова.", "Folder icon updated. If the old icon still appears, sign out of Windows and back in.");
        internal static string Applied => AppLanguage.Pick("Применено · ", "Applied · ");
        internal static string IconCount => AppLanguage.Pick(" · значков — ", " · icons changed — ");
        internal static string Skipped => AppLanguage.Pick(" · пропущено — ", " · skipped — ");
        internal static string Disabling => AppLanguage.Pick("Отключаю…", "Turning off…");
        internal static string CompanionStopped => AppLanguage.Pick("Помощник отключён.", "Companion turned off.");

        // IconManagerChanges
        internal static string IconListChanged => AppLanguage.Pick("Список прежних иконок изменился.", "The list of original icons changed.");
        internal static string ObjectAccess => AppLanguage.Pick("Не удалось получить доступ к «", "Cannot access “");
        internal static string ObjectPermissions => AppLanguage.Pick("». Проверьте права на файл и повторите операцию. Копия сохранена.", "”. Check the file permissions and try again. Your backup was kept.");
        internal static string ShortcutListChanged => AppLanguage.Pick("Список ярлыков изменился. Откройте список ещё раз перед применением.", "The shortcut list changed. Reopen the list before applying.");
        internal static string NoIconTargets => AppLanguage.Pick("Нет доступных объектов для выбранных иконок.", "No available items for the selected icons.");
        internal static string TargetChangedWhileApplying => AppLanguage.Pick("Во время применения изменился объект ", "This item changed while applying the icons — ");
        internal static string TargetChanged => AppLanguage.Pick("Объект изменился: ", "This item changed — ");
        internal static string RestoreIconsFailed => AppLanguage.Pick("Не все иконки восстановлены. Копия сохранена. Повторите восстановление.", "Some icons could not be restored. Your backup was kept. Try restoring again.");
        internal static string RestoreTargetChanged => AppLanguage.Pick("Объект изменился. Повторите восстановление.", "This item changed. Try restoring again.");
        internal static string PartialRestore => AppLanguage.Pick("Не все иконки восстановлены. Копия сохранена. ", "Some icons could not be restored. Your backup was kept. ");
        internal static string IconReferences => AppLanguage.Pick("Сохранились ссылки на иконки KittyApp. Верните перемещённые ярлыки на место или смените их значки и повторите восстановление. Копия сохранена.", "Some shortcuts still use KittyApp icons. Move them back or change their icons and try restoring again. Your backup was kept.");

        // IconManagerFolders
        internal static string QuickAccess => AppLanguage.Pick("Быстрый доступ", "Quick access");
        internal static string FrequentFolders => AppLanguage.Pick("Частые папки", "Frequent folders");

        // IconManagerTargets
        internal static string UserFiles => AppLanguage.Pick("Файлы пользователя", "User files");
        internal static string Bin => AppLanguage.Pick("Корзина", "Recycle Bin");
        internal static string ExtraLink => AppLanguage.Pick("дополнительный ярлык", "extra shortcut");
        internal static string Start => AppLanguage.Pick("Пуск", "Start");
        internal static string WindowsUpdate => AppLanguage.Pick("Центр обновления Windows", "Windows Update");

        // InstallationDialog
        internal static string InstallDaily => AppLanguage.Pick("Каждый день в 13:00 KittyApp будет проверять GitHub и загружать новые версии через Планировщик Windows. Проверку можно отключить в разделе «Обновления».", "Windows Task Scheduler will check GitHub for new versions and download them daily at 1 PM. You can turn this off in Updates.");
        internal static string UpdatesRemainOff => AppLanguage.Pick("Автоматические обновления останутся выключенными.", "Automatic updates will stay off.");
        internal static string Uninstall => AppLanguage.Pick("Удалить KittyApp", "Uninstall KittyApp");
        internal static string InstallOpen => AppLanguage.Pick("Установить и открыть", "Install and open");

        // MachineFolders
        internal static string MissingPrograms => AppLanguage.Pick("Не найдена папка программ Windows.", "Could not find the Windows programs folder.");
        internal static string FolderDialog => AppLanguage.Pick("KittyApp · Обычные папки", "KittyApp · Standard folders");
        internal static string SetFolderFailed => AppLanguage.Pick("Не удалось изменить значок папок для всего ПК.", "Could not change the folder icon for all users.");
        internal static string FolderCanceled => AppLanguage.Pick("Подтверждение отменено. Значок обычных папок не менялся.", "Confirmation canceled. The standard folder icon was left unchanged.");

        // MainWindow
        internal static string SaveSettingsFailed => AppLanguage.Pick("Не удалось сохранить настройки", "Could not save settings");
        internal static string SaveSettingsHint => AppLanguage.Pick("Цвет и размер могут сброситься при следующем запуске.\n", "Your color and size may reset the next time you open KittyApp.\n");
        internal static string EnlargeIcon => AppLanguage.Pick("Нажмите на иконку, чтобы увеличить", "Click an icon to enlarge it");
        internal static string SaveZip => AppLanguage.Pick("Сохранить ZIP", "Save ZIP");
        internal static string ExportHint => AppLanguage.Pick("Сохранить набор в ZIP-архив", "Save this pack as a ZIP file");
        internal static string PreviewCursorFailed => AppLanguage.Pick("Не удалось загрузить курсор для примерки.", "Could not load the cursor preview.");
        internal static string ReadWindowsFailed => AppLanguage.Pick("Не удалось прочитать настройки Windows", "Could not read Windows settings");
        internal static string NoAccess => AppLanguage.Pick("Нет доступа", "Unavailable");
        internal static string DefaultCursors => AppLanguage.Pick("Стандартные курсоры", "Default cursors");
        internal static string RestoreCursorsHint => AppLanguage.Pick("Восстановить указатели, которые были до установки первого набора", "Restore the pointers you used before applying your first pack");
        internal static string RestoreHint => AppLanguage.Pick("Станет доступно после первого применения темы", "Available after you apply your first theme");
        internal static string PackApplied => AppLanguage.Pick("Набор применён", "Pack applied");
        internal static string ApplyCursors => AppLanguage.Pick("Применить курсоры", "Apply cursors");
        internal static string ColorInstalled => AppLanguage.Pick("Эта расцветка уже установлена", "This color is already in use");
        internal static string InstallCursors => AppLanguage.Pick("Установить 17 курсоров · ", "Install 17 cursors · ");
        internal static string HowTo => AppLanguage.Pick("Как пользоваться", "How to use KittyApp");
        internal static string Pixels => AppLanguage.Pick(" пикселей", " pixels");
        internal static string SizeSelected => AppLanguage.Pick("Выбран размер ", "Selected size — ");
        internal static string ApplySize => AppLanguage.Pick(" px. Примените набор, чтобы изменить курсоры в Windows.", " px. Apply the pack to change your Windows cursors.");
        internal static string Refreshing => AppLanguage.Pick("Обновляю…", "Refreshing…");
        internal static string RefreshRequested => AppLanguage.Pick("Windows получила запрос на обновление", "Windows received the refresh request");
        internal static string RefreshHelp => AppLanguage.Pick("Откройте «Пуск» и Проводник заново. Если старые значки остались, сохраните работу и выйдите из учётной записи Windows, затем войдите снова.", "Reopen Start and File Explorer. If you still see old icons, save your work, sign out of Windows and sign back in.");
        internal static string ClearConfirm => AppLanguage.Pick("Очистить данные KittyApp?", "Clear KittyApp data?");
        internal static string Clearing => AppLanguage.Pick("Очищаю…", "Clearing…");
        internal static string DataCleared => AppLanguage.Pick("Данные KittyApp очищены. Прежнее оформление восстановлено.", "KittyApp data cleared. Your previous appearance is back.");
        internal static string WindowsIconHint => AppLanguage.Pick("Значок для ярлыка центра обновления Windows.", "Icon for the Windows Update shortcut.");
        internal static string IconPrefix => AppLanguage.Pick("Иконка · ", "Icon · ");
        internal static string IconSizes => AppLanguage.Pick(" · от 16 до 256 пикселей", " · 16 to 256 pixels");
        internal static string ActionFailed => AppLanguage.Pick("Не удалось завершить действие", "Could not complete the action");
        internal static string PackPrefix => AppLanguage.Pick("Набор «", "The “");
        internal static string PackInstalled => AppLanguage.Pick("» установлен. Приложение можно закрыть.", "” pack is installed. You can close the app.");
        internal static string Restoring => AppLanguage.Pick("Возвращаю…", "Restoring…");
        internal static string AllRestored => AppLanguage.Pick("Прежние иконки и курсоры восстановлены.", "Your previous icons and cursors are back.");
        internal static string IconsRestored => AppLanguage.Pick("Прежние иконки восстановлены.", "Your previous icons are back.");
        internal static string CursorsRestored => AppLanguage.Pick("Прежние курсоры и настройки Windows восстановлены.", "Your previous cursors and Windows settings are back.");
        internal static string SavePack => AppLanguage.Pick("Сохранить набор ", "Save pack ");
        internal static string ZipFilter => AppLanguage.Pick("ZIP-архив|*.zip", "ZIP archive|*.zip");
        internal static string Saving => AppLanguage.Pick("Сохраняю…", "Saving…");
        internal static string ZipSaved => AppLanguage.Pick("Готово! Набор сохранён в ZIP.", "Pack saved as a ZIP file.");

        internal static ResourceDictionary Markup() => new ResourceDictionary
        {
            ["Text.UpdateTitle"] = AppLanguage.Pick("Обновление KittyApp", "KittyApp update"),
            ["Text.UpdateReady"] = AppLanguage.Pick("Обновление готово к запуску", "Your update is ready"),
            ["Text.OpenApp"] = AppLanguage.Pick("Открыть приложение", "Open KittyApp"),
            ["Text.ReleaseNotes"] = AppLanguage.Pick("Что нового  ↗", "What’s new  ↗"),
            ["Text.Close"] = AppLanguage.Pick("Закрыть", "Close"),
            ["Text.Updates"] = Updates,
            ["Text.CheckNow"] = CheckNow,
            ["Text.Appearance"] = AppLanguage.Pick("Оформление", "Appearance"),
            ["Text.CloseHint"] = AppLanguage.Pick("Закрыть (Esc)", "Close (Esc)"),
            ["Text.Style"] = AppLanguage.Pick("Стиль", "Style"),
            ["Text.Background"] = AppLanguage.Pick("Фон", "Background"),
            ["Text.Effects"] = AppLanguage.Pick("Эффекты", "Effects"),
            ["Text.WindowTheme"] = AppLanguage.Pick("Тема окна", "Window theme"),
            ["Text.Accent"] = AppLanguage.Pick("Акцентный цвет", "Accent color"),
            ["Text.AccentHex"] = AppLanguage.Pick("Акцентный цвет в формате HEX", "Accent color in HEX"),
            ["Text.CustomColor"] = AppLanguage.Pick("Свой цвет · #RRGGBB", "Custom color · #RRGGBB"),
            ["Text.Panels"] = AppLanguage.Pick("Панели", "Panels"),
            ["Text.Glass"] = AppLanguage.Pick("Стекло", "Glass"),
            ["Text.Solid"] = AppLanguage.Pick("Сплошные", "Solid"),
            ["Text.Transparency"] = AppLanguage.Pick("Прозрачность", "Transparency"),
            ["Text.Frost"] = AppLanguage.Pick("Размытие под стеклом", "Glass blur"),
            ["Text.FrostHint"] = AppLanguage.Pick("Чтобы увидеть размытие, добавьте изображение во вкладке «Фон».", "Add an image on the Background tab to see the blur."),
            ["Text.BackgroundImage"] = AppLanguage.Pick("Фоновое изображение", "Background image"),
            ["Text.ChooseImage"] = AppLanguage.Pick("Выбрать изображение", "Choose an image"),
            ["Text.DropImage"] = AppLanguage.Pick("Выбрать файл или перетащить сюда", "Choose a file or drop it here"),
            ["Text.ImageTypes"] = AppLanguage.Pick("PNG, JPG или BMP  ·  до 16 МБ", "PNG, JPG or BMP  ·  up to 16 MB"),
            ["Text.ReplaceImage"] = AppLanguage.Pick("Заменить изображение", "Replace image"),
            ["Text.Paste"] = AppLanguage.Pick("Вставить из буфера   Ctrl+V", "Paste from clipboard   Ctrl+V"),
            ["Text.Remove"] = AppLanguage.Pick("Убрать", "Remove"),
            ["Text.ImageBrightness"] = AppLanguage.Pick("Яркость фона", "Background brightness"),
            ["Text.BackgroundBlur"] = AppLanguage.Pick("Размытие фона", "Background blur"),
            ["Text.Glow"] = AppLanguage.Pick("Мягкое свечение и линии", "Soft glow and lines"),
            ["Text.PictureHint"] = AppLanguage.Pick("Копия хранится на этом компьютере. Исходный файл и обои рабочего стола останутся без изменений.", "KittyApp saves a copy on this computer. Your original file and desktop wallpaper stay unchanged."),
            ["Text.Animations"] = AppLanguage.Pick("Плавные анимации", "Smooth animations"),
            ["Text.MotionHint"] = AppLanguage.Pick("Переходы между разделами, появление карточек и отклик кнопок. Учитываются настройки Windows.", "Page transitions, cards and buttons follow your Windows animation settings."),
            ["Text.Transitions"] = AppLanguage.Pick("Переход между разделами", "Page transitions"),
            ["Text.Fade"] = AppLanguage.Pick("Плавный", "Fade"),
            ["Text.Slide"] = AppLanguage.Pick("Сдвиг", "Slide"),
            ["Text.Flip"] = AppLanguage.Pick("Листание", "Flip"),
            ["Text.Jewelry"] = AppLanguage.Pick("Серебряные подвески", "Silver charms"),
            ["Text.JewelryHint"] = AppLanguage.Pick("Цепочки по краям окна и кулоны, которые покачиваются при движении мыши.", "Chains along the edges of the window and charms that sway as you move the pointer."),
            ["Text.Particles"] = AppLanguage.Pick("Частицы на фоне", "Background particles"),
            ["Text.None"] = AppLanguage.Pick("Нет", "None"),
            ["Text.Stars"] = AppLanguage.Pick("Звёзды", "Stars"),
            ["Text.Snow"] = AppLanguage.Pick("Снег", "Snow"),
            ["Text.Reset"] = AppLanguage.Pick("Сбросить", "Reset"),
            ["Text.RestoreAppearance"] = AppLanguage.Pick("Вернуть исходное оформление и убрать свой фон", "Restore the original appearance and remove your background"),
            ["Text.Done"] = AppLanguage.Pick("Готово", "Done"),
            ["Text.Minimize"] = Minimize,
            ["Text.Catalog"] = Catalog,
            ["Text.Icons"] = Icons,
            ["Text.Themes"] = Themes,
            ["Text.Cursors"] = Cursors.Text,
            ["Text.Favorites"] = Favorites,
            ["Text.ThemePacks"] = ThemePacks,
            ["Text.IconPacks"] = IconPacks,
            ["Text.CursorPacks"] = CursorPacks,
            ["Text.AppearanceHint"] = AppLanguage.Pick("Оформление окна (Ctrl+,)", "Window appearance (Ctrl+,)"),
            ["Text.WindowAppearance"] = AppLanguage.Pick("Оформление окна", "Window appearance"),
            ["Text.WindowSize"] = AppLanguage.Pick("Размер окна", "Maximize or restore"),
            ["Text.AppUpdates"] = AppLanguage.Pick("Обновления KittyApp", "KittyApp updates"),
            ["Text.Help"] = Help.Text,
            ["Text.HelpHint"] = AppLanguage.Pick("Как пользоваться (F1)", "How to use KittyApp (F1)"),
            ["Text.Settings"] = Settings,
            ["Text.CollapseMenu"] = CollapseMenu,
            ["Text.AllCollections"] = AppLanguage.Pick("Все коллекции", "All collections"),
            ["Text.SavedCollections"] = AppLanguage.Pick("Избранные коллекции", "Favorite collections"),
            ["Text.SearchHint"] = AppLanguage.Pick("Поиск по названию или цвету", "Search by name or color"),
            ["Text.SearchCatalog"] = AppLanguage.Pick("Поиск по каталогу", "Search catalog"),
            ["Text.Clear"] = AppLanguage.Pick("Очистить", "Clear"),
            ["Text.ClearSearch"] = AppLanguage.Pick("Очистить поиск", "Clear search"),
            ["Text.ShowAll"] = AppLanguage.Pick("Показать все коллекции", "Show all collections"),
            ["Text.BackToCatalog"] = AppLanguage.Pick("Вернуться в каталог", "Back to catalog"),
            ["Text.SelectAll"] = AppLanguage.Pick("Выбрать всё", "Select all"),
            ["Text.DeselectAll"] = AppLanguage.Pick("Снять выбор", "Deselect all"),
            ["Text.TryCursor"] = TryCursor,
            ["Text.LightBackground"] = AppLanguage.Pick("Светлый фон", "Light background"),
            ["Text.DarkBackground"] = AppLanguage.Pick("Тёмный фон", "Dark background"),
            ["Text.TaskbarHint"] = AppLanguage.Pick("Панель задач · Папки и ярлыки можно выбрать перед применением темы.", "Taskbar · Choose folders and shortcuts before applying the theme."),
            ["Text.CurrentWindows"] = AppLanguage.Pick("Сейчас в Windows", "Active in Windows"),
            ["Text.Restore"] = AppLanguage.Pick("Вернуть прежние", "Restore"),
            ["Text.ApplyTheme"] = ApplyTheme,
            ["Text.HelpAppearance"] = AppLanguage.Pick("Нажмите на палитру или Ctrl+, чтобы выбрать стиль панелей, фон и анимации. Свой фон можно перетащить в окно.", "Click the palette or press Ctrl+, to customize panels, backgrounds and animations. Drag an image into the window to use it as your background."),
            ["Text.HelpCursors"] = AppLanguage.Pick("Выберите коллекцию и цвет. Наведите мышь на карточку, чтобы примерить курсор. Размер указателей можно изменить в настройках.", "Choose a collection and color. Hover over a card to try a cursor. You can change the pointer size in Settings."),
            ["Text.HelpIcons"] = AppLanguage.Pick("Выберите папки и ярлыки в списке. «Обычные папки для всего ПК» задаёт общий значок для всех пользователей. Папки с собственным значком и миниатюры сохранят свой вид. Если Проводник показывает старый значок, выйдите из Windows и войдите снова.", "Choose folders and shortcuts from the list. “Standard folders on this PC” sets a shared icon for all users. Custom folder icons and thumbnails stay the same. If File Explorer still shows the old icon, sign out of Windows and back in."),
            ["Text.HelpThemes"] = AppLanguage.Pick("Выберите нужные части темы. KittyApp запомнит ваш выбор после применения. Рамка и помощник перемещаются вместе с окном. Декор можно отключить в настройках.", "Choose the parts you want to change. KittyApp remembers your selection when you apply it. The frame and companion follow the window. You can turn off decorations in Settings."),
            ["Text.HelpRestoreTitle"] = AppLanguage.Pick("Как вернуть всё обратно?", "How do I undo changes?"),
            ["Text.HelpRestore"] = AppLanguage.Pick("«Вернуть прежние» восстанавливает выбранный раздел. В каталоге и разделе «Темы» эта кнопка возвращает курсоры и значки и отключает декор.", "Restore resets the current section. In Catalog and Themes, it restores cursors and icons and turns off decorations."),
            ["Text.GotIt"] = AppLanguage.Pick("Понятно", "Got it"),
            ["Text.CustomizeWindow"] = AppLanguage.Pick("Вид окна и фон", "Window style"),
            ["Text.Taskbar"] = Taskbar.Text,
            ["Text.BackToSettings"] = AppLanguage.Pick("К настройкам", "Back to settings"),
            ["Text.WindowsStartup"] = AppLanguage.Pick("Автозагрузка Windows", "Open Windows Startup apps"),
            ["Text.RemoveTaskbar"] = AppLanguage.Pick("Убрать декор с панели", "Remove taskbar decorations"),
            ["Text.PointerSize"] = AppLanguage.Pick("Размер указателей", "Pointer size"),
            ["Text.PointerSizeHint"] = AppLanguage.Pick("Базовый размер в пикселях при масштабе 100 %. Изменится после применения набора.", "Base size in pixels at 100% scaling. Takes effect when you apply the pack."),
            ["Text.ShowHotspot"] = AppLanguage.Pick("Показывать точку клика в предпросмотре", "Show the click point in previews"),
            ["Text.DisableCompanion"] = AppLanguage.Pick("Отключить помощника и убрать декор", "Turn off the companion and decorations"),
            ["Text.StorageTitle"] = AppLanguage.Pick("Где хранятся курсоры и иконки", "Where your cursors and icons are stored"),
            ["Text.StorageHint"] = AppLanguage.Pick("Здесь же лежит копия прежней схемы. Сохраните эту папку, пока пользуетесь темой.", "This folder also holds your original scheme. Keep it while you use the theme."),
            ["Text.RefreshIcons"] = AppLanguage.Pick("Обновить значки", "Refresh icons"),
            ["Text.RefreshHint"] = AppLanguage.Pick("Если в Windows остались старые картинки", "Use if Windows still shows old icons"),
            ["Text.ClearData"] = AppLanguage.Pick("Очистить данные", "Clear data"),
            ["Text.RestoreSummary"] = AppLanguage.Pick("Вернётся прежнее оформление Windows", "Your previous Windows appearance will return"),
            ["Text.CleanupSummary"] = AppLanguage.Pick("KittyApp вернёт курсоры и значки, отключит декор. Если вы меняли значок папок для всего ПК, Windows запросит подтверждение для его возврата.", "KittyApp will restore cursors and icons and turn off decorations. If you changed the folder icon for all users, Windows will ask you to confirm the reset."),
            ["Text.CleanupItemsTitle"] = AppLanguage.Pick("Что удалится", "What will be deleted"),
            ["Text.CleanupItems"] = AppLanguage.Pick("Избранное, выбор цветов и значков, настройки языка, просмотра и оформления, копия фона, файлы тем, их резервные копии и старые версии приложения. Отменить очистку нельзя.", "Favorites, color and icon selections, language and appearance settings, the saved background, theme files, backups and older versions of the app. This cannot be undone."),
            ["Text.CleanupKeep"] = AppLanguage.Pick("KittyApp, её ярлыки, настройки обновлений и ваши личные файлы останутся на месте.", "KittyApp, its shortcuts, update settings and your personal files will stay in place."),
            ["Text.Cancel"] = Cancel,
            ["Text.TryArea"] = TryArea,
            ["Text.PreviousHint"] = AppLanguage.Pick("Назад (←)", "Previous (←)"),
            ["Text.Previous"] = AppLanguage.Pick("Назад", "Previous"),
            ["Text.NextHint"] = AppLanguage.Pick("Вперёд (→)", "Next (→)"),
            ["Text.Next"] = AppLanguage.Pick("Вперёд", "Next"),
            ["Text.StandardFolders"] = AppLanguage.Pick("Обычные папки для всего ПК", "Standard folders on this PC"),
            ["Text.StandardFoldersHint"] = AppLanguage.Pick("Для всех пользователей, включая новые папки. Потребуется подтверждение Windows.", "For all users, including new folders. Windows will ask for confirmation."),
            ["Text.ButtonDecor"] = AppLanguage.Pick("Дополнительный декор поверх кнопок", "Extra decorations on top of buttons"),
            ["Text.StartTiles"] = AppLanguage.Pick("«Пуск» · закреплённые и список приложений", "Start · Pinned apps and app list"),
            ["Text.TaskbarTiles"] = AppLanguage.Pick("Панель задач · другие приложения", "Taskbar · Other apps"),
            ["Text.StartHint"] = AppLanguage.Pick("«Пуск / KittyApp» добавляет ярлыки. При открытии «Пуска» Windows может скрывать декор поверх кнопок.", "Start / KittyApp adds shortcuts. Windows may hide decorations over buttons when you open Start."),
            ["Text.Apply"] = AppLanguage.Pick("Применить", "Apply"),
            ["Text.AutoUpdate"] = AppLanguage.Pick("Обновлять автоматически каждый день", "Update automatically every day"),
            ["Text.ScheduleHint"] = AppLanguage.Pick("Планировщик Windows проверяет GitHub в 13:00, даже когда хаб закрыт. Пропущенная проверка выполняется при следующем запуске.", "Windows Task Scheduler checks GitHub at 1 PM, even when KittyApp is closed. Missed checks run the next time you open KittyApp."),
            ["Text.RestartHint"] = AppLanguage.Pick("Новая версия откроется при следующем запуске. Курсоры, настройки и избранное сохранятся.", "The new version will open next time. Your cursors, settings and favorites will stay in place."),
            ["Text.ReleaseHistory"] = AppLanguage.Pick("История версий на GitHub  ↗", "Version history on GitHub  ↗"),
            ["Text.Restart"] = Restart,
#if KITTY_PREVIEW
            ["Text.Preview"] = Preview,
            ["Text.PreviewDisabled"] = PreviewDisabled,
            ["Text.PreviewProfile"] = PreviewProfile,
            ["Text.PreviewBuild"] = PreviewBuild,
            ["Text.PreviewUpdates"] = PreviewUpdates,
#endif
            ["Text.Language"] = AppLanguage.Pick("Язык приложения", "App language"),
            ["Text.Automatic"] = AppLanguage.Pick("Как в Windows", "Windows default")
        };
    }
}
