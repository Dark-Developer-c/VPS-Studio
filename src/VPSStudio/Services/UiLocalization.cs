using Avalonia.Controls;
using Avalonia.VisualTree;

namespace VPSStudio.Services;

public static class UiLocalization
{
    private static string _language = "en";

    private static readonly IReadOnlyDictionary<string, string> EnglishToRussian =
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["DewVPS Studio"] = "DewVPS Studio",
            ["⌘ Commands"] = "⌘ Команды",
            ["Git, Docker, NGINX and NPM reference (Ctrl+G / Ctrl+D / Ctrl+N)"] = "Справочник Git, Docker, NGINX и NPM (Ctrl+G / Ctrl+D / Ctrl+N)",
            ["＋  Add server"] = "＋  Добавить сервер",
            ["＋ Add"] = "＋ Добавить",
            ["↗ Connect"] = "↗ Подключить",
            ["＋  Добавить сервер"] = "＋  Add server",
            ["Format"] = "Форматировать",
            ["Run the command (Enter)"] = "Выполнить команду (Enter)",
            ["Connect to a server to execute commands"] = "Подключитесь к серверу для выполнения команд",
            ["Enter: run · Ctrl+Enter: new line"] = "Enter — выполнить · Ctrl+Enter — новая строка",
            ["Create file"] = "Создать файл",
            ["Create folder"] = "Создать папку",
            ["Upload files from this PC"] = "Загрузить файлы с этого компьютера",
            ["Download selected file"] = "Скачать выбранный файл",
            ["Rename selected entry (F2)"] = "Переименовать выбранный объект (F2)",
            ["Delete selected entry"] = "Удалить выбранный объект",
            ["Refresh remote directory"] = "Обновить удалённую директорию",
            ["Add server"] = "Добавить сервер",
            ["Import encrypted server configurations"] = "Импорт зашифрованных конфигураций серверов",
            ["Export encrypted server configurations"] = "Экспорт зашифрованных конфигураций серверов",

            ["Run"] = "Выполнить",
            ["▶ Run"] = "▶ Выполнить",
            ["Sending…"] = "Отправка…",
            ["Browse and manage this server"] = "Просмотр и управление сервером",

            ["Format document"] = "Форматировать документ",
            ["Execute command (Enter)"] = "Запустить команду (Enter)",
            ["Remove selected saved server"] = "Удалить выбранный сервер",
            ["The saved profile and its locally encrypted credentials will be removed. The remote VPS and any SSH private-key file will not be changed."] = "Сохранённый профиль и локально зашифрованные учётные данные будут удалены. Удалённый VPS и файл приватного SSH-ключа не будут затронуты.",
            ["↗  Connect selected server"] = "↗  Подключить выбранный сервер",
            ["Home"] = "Главная",
            ["Upload"] = "Загрузить",
            ["Download"] = "Скачать",
            ["Execute"] = "Запустить",
            ["Enter runs the command · Ctrl+Enter inserts a new line · paste scripts…"] = "Enter — выполнить команду · Ctrl+Enter — новая строка · можно вставлять скрипты…",
            ["Select files to upload"] = "Выберите файлы для загрузки",
            ["Save downloaded file"] = "Сохранить скачанный файл",
            ["Overwrite remote file?"] = "Перезаписать удалённый файл?",
            ["Overwrite"] = "Перезаписать",
            ["Upload failed"] = "Не удалось загрузить файл",
            ["Download failed"] = "Не удалось скачать файл",
            ["Export server configurations"] = "Экспорт конфигураций серверов",
            ["Import server configurations"] = "Импорт конфигураций серверов",
            ["Export passphrase"] = "Парольная фраза экспорта",
            ["Confirm passphrase"] = "Подтвердите парольную фразу",
            ["Enter the passphrase."] = "Введите парольную фразу.",
            ["Use at least 12 characters for a portable export passphrase."] = "Используйте не менее 12 символов для переносимого экспорта.",
            ["Passphrases do not match."] = "Парольные фразы не совпадают.",
            ["Export"] = "Экспортировать",
            ["No server profiles"] = "Нет профилей серверов",
            ["Add at least one server before exporting configurations."] = "Добавьте хотя бы один сервер перед экспортом конфигураций.",
            ["Export completed"] = "Экспорт завершён",
            ["Import completed"] = "Импорт завершён",
            ["Rename remote entry"] = "Переименовать удалённый объект",
            ["Enter a new name for '"] = "Введите новое имя для '",
            ["Could not rename remote entry"] = "Не удалось переименовать удалённый объект",
            ["Rename failed"] = "Не удалось переименовать",
            ["GETTING STARTED"] = "НАЧАЛО РАБОТЫ",
            ["SSH CONNECTIONS"] = "SSH-ПОДКЛЮЧЕНИЯ",
            ["SFTP FILES"] = "ФАЙЛЫ SFTP",
            ["CODE & TERMINAL"] = "КОД И ТЕРМИНАЛ",
            ["A focused workspace for secure server access, remote files and code."] = "Рабочее пространство для безопасного доступа к серверам, удалённым файлам и коду.",
            ["Manage saved VPS profiles and connect securely with passwords or SSH keys."] = "Управляйте сохранёнными профилями VPS и безопасно подключайтесь по паролю или SSH-ключу.",
            ["Browse remote directories, upload and download files, and edit text directly on the server."] = "Просматривайте удалённые каталоги, загружайте и скачивайте файлы, редактируйте текст прямо на сервере.",
            ["Work in a syntax-highlighted editor and run single or multi-line shell scripts."] = "Работайте в редакторе с подсветкой синтаксиса и запускайте однострочные команды и многострочные скрипты.",
            ["Add a server, select its profile in the left panel and connect. Double-click remote files to open them in the editor. Use the terminal to run commands or multi-line scripts. Drag the panel dividers to customize your workspace."] = "Добавьте сервер, выберите его профиль на левой панели и подключитесь. Дважды щёлкните удалённый файл, чтобы открыть его в редакторе. Используйте терминал для команд и многострочных скриптов. Перетаскивайте разделители панелей, чтобы настроить рабочее пространство.",
            ["Connect to VPS"] = "Подключиться к VPS",
            ["Connect selected server"] = "Подключить выбранный сервер",
            ["Customize the workspace, code editor and update settings."] = "Настройте рабочее пространство, редактор кода и параметры обновлений.",
            ["General"] = "Общие",
            ["Code Format"] = "Форматирование кода",
            ["Updates"] = "Обновления",
            ["Editor appearance and formatting defaults"] = "Внешний вид редактора и параметры форматирования",
            ["Font family"] = "Семейство шрифтов",
            ["Font size"] = "Размер шрифта",
            ["Editor color theme"] = "Цветовая тема редактора",
            ["Tab width"] = "Размер отступа Tab",
            ["Insert spaces when pressing Tab"] = "Вставлять пробелы при нажатии Tab",
            ["Show line numbers"] = "Показывать номера строк",
            ["Wrap long lines"] = "Переносить длинные строки",
            ["Preview"] = "Предпросмотр",
            ["Dark+"] = "Тёмная+",
            ["Light+"] = "Светлая+",
            ["Midnight Blue"] = "Полуночный синий",
            ["Application updates"] = "Обновления приложения",
            ["Installed version"] = "Установленная версия",
            ["Updates are distributed through the official GitHub Releases page. Automatic update checks run once when the application starts."] = "Обновления публикуются на официальной странице GitHub Releases. Автоматическая проверка выполняется один раз при запуске приложения.",
            ["Check for updates now"] = "Проверить обновления",
            ["Release history"] = "История выпусков",
            ["Loading release history…"] = "Загрузка истории выпусков…",
            ["Could not load release history"] = "Не удалось загрузить историю выпусков",
            ["No published releases were found."] = "Опубликованные выпуски не найдены.",
            ["Recent releases from GitHub"] = "Последние выпуски на GitHub",
            ["Open release"] = "Открыть выпуск",
            ["Refresh release list"] = "Обновить список выпусков",
            ["Published"] = "Опубликован",
            ["Enter executes the command; Ctrl+Enter inserts a new line."] = "Enter — выполнить команду; Ctrl+Enter — вставить новую строку.",
            ["View release history on GitHub"] = "История выпусков на GitHub",
            ["An update check is already running"] = "Проверка обновлений уже выполняется",
            ["REMOTE WORKSPACE"] = "УДАЛЁННАЯ РАБОЧАЯ СРЕДА",
            ["SSH WORKSPACE"] = "SSH-ПОДКЛЮЧЕНИЕ",
            ["No server selected"] = "Сервер не выбран",
            ["↗  Connect"] = "↗  Подключить",
            ["Disconnect"] = "Отключить",
            ["Settings"] = "Настройки",
            ["⚙  Settings"] = "⚙  Настройки",
            ["SERVERS"] = "СЕРВЕРЫ",
            ["REMOTE FILES"] = "УДАЛЁННЫЕ ФАЙЛЫ",
            ["Remote directory"] = "Удалённая директория",
            ["Go"] = "Перейти",
            ["＋ File"] = "＋ Файл",
            ["＋ Folder"] = "＋ Папка",
            ["✎ Rename"] = "✎ Переименовать",
            ["Delete"] = "Удалить",
            ["Remove saved server"] = "Удалить сохранённый сервер",
            ["Remove server"] = "Удалить сервер",
            ["Remove"] = "Убрать",
            ["Server removed with a credential cleanup warning"] = "Сервер удалён, но возникла проблема очистки учётных данных",
            ["Could not remove saved server"] = "Не удалось удалить сохранённый сервер",
            ["Enter executes the command · Ctrl+Enter inserts a new line · paste scripts…"] = "Enter — запустить команду · Ctrl+Enter — новая строка · можно вставлять скрипты…",
            ["Connect to selected server"] = "Подключиться к выбранному серверу",
            ["Disconnect from server"] = "Отключиться от сервера",
            ["Go to directory"] = "Перейти в директорию",
            ["EDITOR"] = "РЕДАКТОР",
            ["Save  Ctrl+S"] = "Сохранить  Ctrl+S",
            ["Close tab"] = "Закрыть вкладку",
            ["TERMINAL"] = "ТЕРМИНАЛ",
            ["No active SSH session"] = "Нет активной SSH-сессии",
            ["Clear"] = "Очистить",
            ["Connect to a server to enter commands…"] = "Подключитесь к серверу, чтобы вводить команды…",
            ["Type a shell command and press Enter…"] = "Введите команду и нажмите Enter…",
            ["Ready"] = "Готово",
            ["Your servers. Your files. Your control."] = "Ваши серверы. Ваши файлы. Ваш контроль.",
            ["Add a server from the top bar, select it in the explorer and connect.\n\n" +
             "Once connected, browse remote files, double-click a text file to edit it,\n" +
             "and use the terminal panel to run commands.\n\n" +
             "Ctrl + S   Save remote file\nCtrl + W   Close active tab\nCtrl + A   Select all text in the editor"] =
                "Добавьте сервер через верхнюю панель, выберите его в обозревателе и подключитесь.\n\n" +
                "После подключения просматривайте удалённые файлы, открывайте текстовые файлы двойным щелчком\n" +
                "и выполняйте команды в панели терминала.\n\n" +
                "Ctrl + S   Сохранить удалённый файл\nCtrl + W   Закрыть активную вкладку\nCtrl + A   Выделить весь текст в редакторе",
            ["Customize the appearance and language of DewVPS Studio."] = "Настройте внешний вид и язык DewVPS Studio.",
            ["Interface language"] = "Язык интерфейса",
            ["Appearance"] = "Тема оформления",
            ["Accent color"] = "Акцентный цвет",
            ["OLED Black"] = "Чёрная OLED",
            ["Warm Graphite"] = "Тёплый графит",
            ["Violet"] = "Фиолетовый",
            ["Amber"] = "Янтарный",
            ["Rose"] = "Розовый",
            ["Custom"] = "Свой",
            ["UI font family"] = "Шрифт интерфейса",
            ["UI font size"] = "Размер шрифта интерфейса",
            ["UI scale"] = "Масштаб интерфейса",
            ["Layout density"] = "Плотность интерфейса",
            ["Corner style"] = "Скругление элементов",
            ["Button appearance"] = "Стиль кнопок",
            ["Motion effects"] = "Анимации",
            ["Surface contrast"] = "Контраст панелей",
            ["Custom accent (HEX)"] = "Свой акцент (HEX)",
            ["Show status bar"] = "Показывать строку состояния",
            ["Show workspace details"] = "Показывать сведения о рабочем месте",
            ["Workspace appearance"] = "Внешний вид рабочей среды",
            ["Layout and interaction"] = "Расположение и взаимодействие",
            ["Compact"] = "Компактная",
            ["Comfortable"] = "Комфортная",
            ["Spacious"] = "Просторная",
            ["Sharp"] = "Острые углы",
            ["Soft"] = "Мягкие углы",
            ["Rounded"] = "Скруглённые",
            ["Filled"] = "Заливка",
            ["Outline"] = "Контур",
            ["Minimal"] = "Минималистичные",
            ["Off"] = "Выключено",
            ["Subtle"] = "Ненавязчивые",
            ["Expressive"] = "Выразительные",
            ["Low"] = "Низкий",
            ["Normal"] = "Обычный",
            ["High"] = "Высокий",
            ["Valid HEX color, for example #E05263"] = "Корректный HEX-цвет, например #E05263",
            ["English"] = "Английский",
            ["Русский"] = "Русский",
            ["Dark"] = "Тёмная",
            ["Light"] = "Светлая",
            ["Blue"] = "Синий",
            ["Purple"] = "Фиолетовый",
            ["Teal"] = "Бирюзовый",
            ["Green"] = "Зелёный",
            ["Crimson"] = "Малиновый",
            ["Red"] = "Красный",
            ["Midnight Crimson"] = "Полуночный малиновый",
            ["Cancel"] = "Отмена",
            ["Save settings"] = "Сохранить настройки",
            ["Settings saved"] = "Настройки сохранены",
            ["Checking GitHub for updates…"] = "Проверяем обновления на GitHub…",
            ["You are using the latest version of DewVPS Studio."] = "У вас установлена последняя версия DewVPS Studio.",
            ["No published release was found. The current version will be kept."] = "Опубликованный релиз не найден. Текущая версия сохранена.",
            ["Update check timed out — continuing normally"] = "Проверка обновлений превысила лимит времени. Продолжаем работу.",
            ["Update check unavailable — continuing normally"] = "Не удалось проверить обновления. Продолжаем работу.",
            ["Update ready"] = "Обновление готово",
            ["DewVPS Studio update ready"] = "Доступно обновление DewVPS Studio",
            ["Restart and update"] = "Перезапустить и обновить",
            ["Update source is not configured"] = "Источник обновлений не настроен",
            ["Automatic update checks are disabled or not configured"] = "Автоматическая проверка обновлений отключена или не настроена",
            ["Update checks are available after installing DewVPS Studio"] = "Проверка обновлений доступна после установки DewVPS Studio",
            ["GitHub is unavailable — continuing normally"] = "GitHub недоступен. Продолжаем работу.",
            ["Could not read the latest GitHub release version — continuing normally"] = "Не удалось определить версию последнего релиза GitHub. Продолжаем работу.",
            ["Close"] = "Закрыть",
            ["Continue"] = "Продолжить",
            ["Create"] = "Создать",
            ["Create remote file"] = "Создать удалённый файл",
            ["Create remote folder"] = "Создать удалённую папку",
            ["Delete permanently"] = "Удалить безвозвратно",
            ["Trust and connect"] = "Доверять и подключиться",
            ["Name"] = "Имя",
            ["Add SSH server"] = "Добавить SSH-сервер",
            ["New server connection"] = "Новое подключение к серверу",
            ["Save an SSH profile to reconnect without re-entering the server details."] = "Сохраните SSH-профиль, чтобы подключаться повторно без повторного ввода данных сервера.",
            ["Display name"] = "Отображаемое имя",
            ["IP address or hostname"] = "IP-адрес или имя хоста",
            ["SSH port"] = "SSH-порт",
            ["Username"] = "Имя пользователя",
            ["Authentication"] = "Способ авторизации",
            ["Password"] = "Пароль",
            ["Private key file path"] = "Путь к файлу приватного ключа",
            ["Private key passphrase (optional)"] = "Парольная фраза ключа (необязательно)",
            ["Remember credentials (encrypted with Windows DPAPI)"] = "Запомнить учётные данные (шифрование Windows DPAPI)",
            ["For the first connection, DewVPS Studio will show the server's SHA-256 host-key fingerprint and ask you to trust it. A changed fingerprint is blocked."] = "При первом подключении DewVPS Studio покажет SHA-256-отпечаток ключа сервера и попросит подтвердить доверие. При изменении отпечатка подключение будет заблокировано.",
            ["Save server"] = "Сохранить сервер",
            ["Name, host and username are required."] = "Необходимо указать имя, хост и имя пользователя.",
            ["Enter a valid TCP port between 1 and 65535."] = "Введите корректный TCP-порт от 1 до 65535.",
            ["Enter the SSH password, or choose private-key authentication."] = "Введите SSH-пароль или выберите авторизацию по приватному ключу.",
            ["Select the path to an SSH private key."] = "Укажите путь к приватному SSH-ключу.",
            ["SSH private key"] = "Приватный SSH-ключ",
            ["Production VPS"] = "Рабочий VPS",
            ["SSH password"] = "SSH-пароль",
            ["Key passphrase"] = "Парольная фраза ключа",
            ["Update check completed"] = "Проверка обновлений завершена",
            ["Could not load saved servers"] = "Не удалось загрузить сохранённые серверы",
            ["Failed to load server profiles"] = "Не удалось загрузить профили серверов",
            ["Connection failed"] = "Не удалось подключиться",
            ["Disconnected"] = "Отключено",
            ["Connection cancelled — host key not trusted"] = "Подключение отменено: ключ сервера не подтверждён",
            ["Could not read remote directory"] = "Не удалось прочитать удалённую директорию",
            ["Delete failed"] = "Не удалось удалить объект",
            ["Save failed"] = "Не удалось сохранить файл",
            ["Server already exists"] = "Сервер уже существует",
            ["Select a server"] = "Выберите сервер",
            ["Choose a saved server profile in the left panel, or add a new one."] = "Выберите сохранённый профиль сервера на левой панели или добавьте новый.",
            ["Could not decrypt saved credentials"] = "Не удалось расшифровать сохранённые учётные данные",
            ["Verify SSH host key"] = "Проверка SSH-ключа сервера",
            ["SSH connection failed"] = "Ошибка SSH-подключения",
            ["SFTP directory error"] = "Ошибка каталога SFTP",
            ["Could not delete remote entry"] = "Не удалось удалить удалённый объект",
            ["Could not create remote file"] = "Не удалось создать удалённый файл",
            ["Could not create remote folder"] = "Не удалось создать удалённую папку",
            ["Invalid name"] = "Некорректное имя",
            ["Delete remote entry?"] = "Удалить удалённый объект?",
            ["Cannot edit this file"] = "Невозможно редактировать этот файл",
            ["Could not open remote file"] = "Не удалось открыть удалённый файл",
            ["Formatter unavailable"] = "Форматтер недоступен",
            ["Could not save remote file"] = "Не удалось сохранить удалённый файл",
            ["Unsaved changes"] = "Несохранённые изменения",
            ["Discard"] = "Отбросить",
            ["Could not save settings"] = "Не удалось сохранить настройки",
            ["Only empty remote folders can be deleted in this version."] = "В этой версии можно удалять только пустые удалённые папки.",
            ["This permanently removes the remote file."] = "Это действие безвозвратно удалит удалённый файл.",
            ["This action cannot be undone."] = "Это действие нельзя отменить.",
            ["The remote file has not been changed."] = "Удалённый файл не был изменён.",
            ["Enter a single file or folder name. Names cannot be empty, '.' or '..', and cannot contain path separators."] = "Введите одно имя файла или папки. Имя не может быть пустым, '.' или '..' и не должно содержать разделители пути.",
            ["The folder may not be empty. This command only removes empty folders.\n\n"] = "Папка может быть не пустой. Эта команда удаляет только пустые папки.\n\n",
            ["A server with the same host, port and username is already saved. Select the existing profile in the server list instead."] = "Сервер с таким хостом, портом и именем пользователя уже сохранён. Выберите существующий профиль в списке серверов.",
            ["Restart DewVPS Studio now to install the update? If you choose later, the prepared update will be applied on the next launch."] = "Перезапустить DewVPS Studio сейчас для установки обновления? Если выбрать позже, подготовленное обновление будет применено при следующем запуске."
        };

    // Several English labels can legitimately translate to the same Russian word.
    // Group before building the reverse map so a harmless translation collision
    // can never crash application startup. The first declared source string wins
    // deterministically; user-facing labels below are kept distinct where practical.
    private static readonly IReadOnlyDictionary<string, string> RussianToEnglish =
        EnglishToRussian
            .Where(pair => !string.Equals(pair.Key, pair.Value, StringComparison.Ordinal))
            .GroupBy(pair => pair.Value, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.First().Key, StringComparer.Ordinal);

    public static bool IsRussian => _language == "ru";

    public static void SetLanguage(string? language)
        => _language = string.Equals(language, "ru", StringComparison.OrdinalIgnoreCase) ? "ru" : "en";

    public static string T(string value)
    {
        if (_language == "ru")
            return EnglishToRussian.TryGetValue(value, out var translated) ? translated : TranslateDynamic(value, toRussian: true);

        return RussianToEnglish.TryGetValue(value, out var translatedBack) ? translatedBack : TranslateDynamic(value, toRussian: false);
    }

    public static void Apply(Window window)
    {
        window.Title = T("DewVPS Studio");
        foreach (var control in window.GetVisualDescendants().OfType<Control>())
        {
            if (ToolTip.GetTip(control) is string tooltip)
                ToolTip.SetTip(control, T(tooltip));

            switch (control)
            {
                case TextBlock textBlock when textBlock.Text is not null:
                    textBlock.Text = T(textBlock.Text);
                    break;
                case TextBox textBox when textBox.PlaceholderText is not null:
                    textBox.PlaceholderText = T(textBox.PlaceholderText);
                    break;
                case TabItem tabItem when tabItem.Header is string header:
                    tabItem.Header = T(header);
                    break;
                case ContentControl contentControl when contentControl.Content is string content:
                    contentControl.Content = T(content);
                    break;
            }
        }
    }

    private static string TranslateDynamic(string value, bool toRussian)
    {
        if (toRussian)
        {
            if (value.StartsWith("Preview ", StringComparison.Ordinal))
                return "Предварительная версия " + value["Preview ".Length..];
            if (value.StartsWith("DewVPS Studio ", StringComparison.Ordinal))
                return value;
            if (value.StartsWith("Connected to ", StringComparison.Ordinal))
                return "Подключено к " + value["Connected to ".Length..];
            if (value.StartsWith("Connecting to ", StringComparison.Ordinal))
                return "Подключение к " + value["Connecting to ".Length..];
            if (value.EndsWith(" · connected", StringComparison.Ordinal))
                return value[..^" · connected".Length] + " · подключено";
            if (value.StartsWith("Opened ", StringComparison.Ordinal))
                return "Открыт файл: " + value["Opened ".Length..];
            if (value.StartsWith("Saved ", StringComparison.Ordinal))
                return "Сохранено: " + value["Saved ".Length..];
            if (value.StartsWith("Formatted ", StringComparison.Ordinal))
                return "Форматирование выполнено: " + value["Formatted ".Length..];
            if (value.StartsWith("Downloading DewVPS Studio ", StringComparison.Ordinal))
                return "Загрузка DewVPS Studio " + value["Downloading DewVPS Studio ".Length..];
            if (value.StartsWith("Downloading update: ", StringComparison.Ordinal))
                return "Загрузка обновления: " + value["Downloading update: ".Length..];
            if (value.StartsWith("Uploading ", StringComparison.Ordinal))
                return "Загрузка на сервер: " + value["Uploading ".Length..];
            if (value.StartsWith("Uploaded ", StringComparison.Ordinal))
                return "Загружено на сервер: " + value["Uploaded ".Length..];
            if (value.StartsWith("Downloading ", StringComparison.Ordinal))
                return "Скачивание с сервера: " + value["Downloading ".Length..];
            if (value.StartsWith("Downloaded ", StringComparison.Ordinal))
                return "Скачано с сервера: " + value["Downloaded ".Length..];
            if (value.StartsWith("Enter the name of the new file in ", StringComparison.Ordinal))
                return "Введите имя нового файла в " + value["Enter the name of the new file in ".Length..];
            if (value.StartsWith("Enter the name of the new folder in ", StringComparison.Ordinal))
                return "Введите имя новой папки в " + value["Enter the name of the new folder in ".Length..];
            if (value.StartsWith("Delete '", StringComparison.Ordinal) && value.Contains("' from the server?\n\n", StringComparison.Ordinal))
            {
                var marker = "' from the server?\n\n";
                var markerIndex = value.IndexOf(marker, StringComparison.Ordinal);
                var name = value["Delete '".Length..markerIndex];
                var tail = value[(markerIndex + marker.Length)..];
                var descriptionMarker = "\n\nThis action cannot be undone.";
                var descriptionIndex = tail.IndexOf(descriptionMarker, StringComparison.Ordinal);
                var description = descriptionIndex >= 0 ? tail[..descriptionIndex] : tail;
                return $"Удалить '{name}' с сервера?\n\n{T(description)}\n\nЭто действие нельзя отменить.";
            }
            if (value.StartsWith("Discard unsaved changes to ", StringComparison.Ordinal) && value.EndsWith("? The remote file has not been changed.", StringComparison.Ordinal))
            {
                var name = value["Discard unsaved changes to ".Length..^"? The remote file has not been changed.".Length];
                return $"Отбросить несохранённые изменения в {name}? Удалённый файл не был изменён.";
            }
            if (value.StartsWith("This is the first connection to ", StringComparison.Ordinal) && value.Contains(". Verify this SHA-256 fingerprint", StringComparison.Ordinal))
            {
                var marker = ". Verify this SHA-256 fingerprint using a trusted source or your VPS provider's console before accepting it:\n\nSHA256:";
                var markerIndex = value.IndexOf(marker, StringComparison.Ordinal);
                if (markerIndex >= 0)
                {
                    var host = value["This is the first connection to ".Length..markerIndex];
                    var afterFingerprint = value[(markerIndex + marker.Length)..];
                    var fingerprintEnd = afterFingerprint.IndexOf("\n\n", StringComparison.Ordinal);
                    var fingerprint = fingerprintEnd >= 0 ? afterFingerprint[..fingerprintEnd] : afterFingerprint;
                    return $"Это первое подключение к {host}. Перед подтверждением сверьте этот SHA-256-отпечаток с доверенным источником или консолью VPS-провайдера:\n\nSHA256:{fingerprint}\n\nПринимайте его, только если отпечаток совпадает с сервером, к которому вы собирались подключиться.";
                }
            }
            if (value.StartsWith("Version ", StringComparison.Ordinal) && value.Contains(" has been downloaded and verified.", StringComparison.Ordinal))
            {
                var marker = " has been downloaded and verified.";
                var markerIndex = value.IndexOf(marker, StringComparison.Ordinal);
                var version = value["Version ".Length..markerIndex];
                return $"Версия {version} загружена и проверена.\n\nПерезапустить DewVPS Studio сейчас для установки обновления? Если выбрать позже, подготовленное обновление будет применено при следующем запуске.";
            }
            if (value.StartsWith("Loaded ", StringComparison.Ordinal) && value.Contains(" saved server profile", StringComparison.Ordinal))
                return "Загружено профилей серверов: " + value["Loaded ".Length..].Split(' ')[0];
            if (value.StartsWith("Enter a new name for '", StringComparison.Ordinal) && value.EndsWith("':", StringComparison.Ordinal))
                return "Введите новое имя для " + value["Enter a new name for '".Length..^2] + ":";
            if (value.StartsWith("Renamed ", StringComparison.Ordinal) && value.Contains(" to ", StringComparison.Ordinal))
                return "Переименовано: " + value["Renamed ".Length..];
            if (value.StartsWith("Created remote file: ", StringComparison.Ordinal))
                return "Создан удалённый файл: " + value["Created remote file: ".Length..];
            if (value.StartsWith("Created remote folder: ", StringComparison.Ordinal))
                return "Создана удалённая папка: " + value["Created remote folder: ".Length..];
            if (value.StartsWith("Deleted remote entry: ", StringComparison.Ordinal))
                return "Удалён объект: " + value["Deleted remote entry: ".Length..];
            if (value.StartsWith("Create file failed", StringComparison.Ordinal))
                return "Не удалось создать файл";
            if (value.StartsWith("Create folder failed", StringComparison.Ordinal))
                return "Не удалось создать папку";
            if (value.StartsWith("Loaded ", StringComparison.Ordinal) && value.Contains(" item(s) from ", StringComparison.Ordinal))
            {
                var marker = " item(s) from ";
                var markerIndex = value.IndexOf(marker, StringComparison.Ordinal);
                var count = value["Loaded ".Length..markerIndex];
                var path = value[(markerIndex + marker.Length)..];
                return $"Загружено элементов: {count} · {path}";
            }
            if (value.StartsWith("Saved server profile: ", StringComparison.Ordinal))
                return "Профиль сервера сохранён: " + value["Saved server profile: ".Length..];
            if (value.StartsWith("Removed saved server: ", StringComparison.Ordinal))
                return "Удалён сохранённый сервер: " + value["Removed saved server: ".Length..];
            if (value.StartsWith("Update ", StringComparison.Ordinal) && value.EndsWith(" ready — will apply next launch", StringComparison.Ordinal))
                return "Обновление " + value["Update ".Length..^" ready — will apply next launch".Length] + " готово — установится при следующем запуске";
        }
        else
        {
            if (value.StartsWith("Предварительная версия ", StringComparison.Ordinal))
                return "Preview " + value["Предварительная версия ".Length..];
            if (value.StartsWith("Подключено к ", StringComparison.Ordinal))
                return "Connected to " + value["Подключено к ".Length..];
            if (value.StartsWith("Подключение к ", StringComparison.Ordinal))
                return "Connecting to " + value["Подключение к ".Length..];
            if (value.EndsWith(" · подключено", StringComparison.Ordinal))
                return value[..^" · подключено".Length] + " · connected";
            if (value.StartsWith("Открыт файл: ", StringComparison.Ordinal))
                return "Opened " + value["Открыт файл: ".Length..];
            if (value.StartsWith("Сохранено: ", StringComparison.Ordinal))
                return "Saved " + value["Сохранено: ".Length..];
            if (value.StartsWith("Форматирование выполнено: ", StringComparison.Ordinal))
                return "Formatted " + value["Форматирование выполнено: ".Length..];
            if (value.StartsWith("Загрузка DewVPS Studio ", StringComparison.Ordinal))
                return "Downloading DewVPS Studio " + value["Загрузка DewVPS Studio ".Length..];
            if (value.StartsWith("Загрузка обновления: ", StringComparison.Ordinal))
                return "Downloading update: " + value["Загрузка обновления: ".Length..];
            if (value.StartsWith("Введите имя нового файла в ", StringComparison.Ordinal))
                return "Enter the name of the new file in " + value["Введите имя нового файла в ".Length..];
            if (value.StartsWith("Введите имя новой папки в ", StringComparison.Ordinal))
                return "Enter the name of the new folder in " + value["Введите имя новой папки в ".Length..];
            if (value.StartsWith("Удалить '", StringComparison.Ordinal) && value.Contains("' с сервера?\n\n", StringComparison.Ordinal))
            {
                var marker = "' с сервера?\n\n";
                var markerIndex = value.IndexOf(marker, StringComparison.Ordinal);
                var name = value["Удалить '".Length..markerIndex];
                var tail = value[(markerIndex + marker.Length)..];
                var descriptionMarker = "\n\nЭто действие нельзя отменить.";
                var descriptionIndex = tail.IndexOf(descriptionMarker, StringComparison.Ordinal);
                var description = descriptionIndex >= 0 ? tail[..descriptionIndex] : tail;
                return $"Delete '{name}' from the server?\n\n{T(description)}\n\nThis action cannot be undone.";
            }
            if (value.StartsWith("Отбросить несохранённые изменения в ", StringComparison.Ordinal) && value.EndsWith("? Удалённый файл не был изменён.", StringComparison.Ordinal))
            {
                var name = value["Отбросить несохранённые изменения в ".Length..^"? Удалённый файл не был изменён.".Length];
                return $"Discard unsaved changes to {name}? The remote file has not been changed.";
            }
            if (value.StartsWith("Это первое подключение к ", StringComparison.Ordinal) && value.Contains(". Перед подтверждением сверьте этот SHA-256-отпечаток", StringComparison.Ordinal))
            {
                const string marker = ". Перед подтверждением сверьте этот SHA-256-отпечаток с доверенным источником или консолью VPS-провайдера:\n\nSHA256:";
                var markerIndex = value.IndexOf(marker, StringComparison.Ordinal);
                if (markerIndex >= 0)
                {
                    var host = value["Это первое подключение к ".Length..markerIndex];
                    var afterFingerprint = value[(markerIndex + marker.Length)..];
                    var fingerprintEnd = afterFingerprint.IndexOf("\n\n", StringComparison.Ordinal);
                    var fingerprint = fingerprintEnd >= 0 ? afterFingerprint[..fingerprintEnd] : afterFingerprint;
                    return $"This is the first connection to {host}. Verify this SHA-256 fingerprint using a trusted source or your VPS provider's console before accepting it:\n\nSHA256:{fingerprint}\n\nOnly accept it if the fingerprint matches the server you intended to reach.";
                }
            }
            if (value.StartsWith("Версия ", StringComparison.Ordinal) && value.Contains(" загружена и проверена.", StringComparison.Ordinal))
            {
                var marker = " загружена и проверена.";
                var markerIndex = value.IndexOf(marker, StringComparison.Ordinal);
                var version = value["Версия ".Length..markerIndex];
                return $"Version {version} has been downloaded and verified.\n\nRestart DewVPS Studio now to install the update? If you choose later, the prepared update will be applied on the next launch.";
            }
            if (value.StartsWith("Введите новое имя для ", StringComparison.Ordinal))
                return "Enter a new name for " + value["Введите новое имя для ".Length..];
            if (value.StartsWith("Переименовано: ", StringComparison.Ordinal))
                return "Renamed " + value["Переименовано: ".Length..];
            if (value.StartsWith("Создан удалённый файл: ", StringComparison.Ordinal))
                return "Created remote file: " + value["Создан удалённый файл: ".Length..];
            if (value.StartsWith("Создана удалённая папка: ", StringComparison.Ordinal))
                return "Created remote folder: " + value["Создана удалённая папка: ".Length..];
            if (value.StartsWith("Удалён объект: ", StringComparison.Ordinal))
                return "Deleted remote entry: " + value["Удалён объект: ".Length..];
            if (value.StartsWith("Профиль сервера сохранён: ", StringComparison.Ordinal))
                return "Saved server profile: " + value["Профиль сервера сохранён: ".Length..];
            if (value.StartsWith("Удалён сохранённый сервер: ", StringComparison.Ordinal))
                return "Removed saved server: " + value["Удалён сохранённый сервер: ".Length..];
        }

        return value;
    }
}
