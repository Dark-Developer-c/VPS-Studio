<div align="center">

# DewVPS Studio

### Единая рабочая среда для управления VPS-серверами

SSH · SFTP · Редактор кода · Терминал · Автоматические обновления

[Официальный репозиторий](https://github.com/Dark-Developer-c/VPS-Studio) · [Релизы](https://github.com/Dark-Developer-c/VPS-Studio/releases)

</div>

---

## О проекте

**DewVPS Studio** — настольное приложение для Windows, объединяющее инструменты удалённого администрирования серверов в одном интерфейсе. Оно позволяет подключаться к VPS по SSH, работать с удалёнными файлами через SFTP, редактировать конфигурации и исходный код, а также выполнять команды на сервере.

Интерфейс построен вокруг привычной рабочей области разработчика: файловый обозреватель, редактор с вкладками и терминальная панель. Размеры основных панелей можно настраивать под собственный рабочий процесс.

## Возможности

### Подключение к серверам

- Подключение по IP-адресу или доменному имени с настройкой SSH-порта.
- Авторизация по паролю или SSH-ключу с поддержкой парольной фразы ключа.
- Сохранение профилей серверов для быстрого повторного подключения.
- Одновременная работа с несколькими серверными сессиями.
- Проверка SHA-256-отпечатка SSH host key и закрепление доверенного ключа за профилем.

### Удалённый файловый менеджер

- Просмотр каталогов и файлов на сервере через SFTP.
- Переход по структуре директорий.
- Создание файлов и папок.
- Удаление файлов и пустых директорий с подтверждением действия.
- Открытие файлов двойным щелчком в редакторе.

### Редактор кода и конфигураций

- Несколько документов в отдельных вкладках.
- Подсветка синтаксиса для распространённых языков и форматов.
- Нумерация строк, стандартное выделение текста и операции с буфером обмена.
- Отмена и повтор изменений.
- Сохранение изменений непосредственно на удалённый сервер.
- Поддержка распространённых текстовых кодировок и сохранение исходного формата окончания строк.
- Работа с текстовыми файлами независимо от расширения. Бинарные файлы не открываются как текст, чтобы избежать повреждения данных.

### Форматирование

В редактор встроено форматирование JSON, XML-подобных файлов и конфигураций Nginx. Для других языков можно использовать внешние форматтеры, установленные в Windows и доступные через `PATH`.

Поддерживаются интеграции с распространёнными инструментами форматирования, включая Black, clang-format, Prettier, gofmt, rustfmt и shfmt. Доступность форматирования зависит от типа файла и установленного инструмента.

<<<<<<< HEAD
### Терминал
=======
- Выполнение команд на удалённом сервере через интерактивную SSH shell-сессию.
- Многострочное поле ввода для больших команд и скриптов.
- `Enter` выполняет команду, `Ctrl+Enter` добавляет новую строку; вставленные многострочные скрипты выполняются одним блоком.
- Вывод команд отображается в терминальной панели.
- Многострочный ввод передаётся в рамках одной интерактивной shell-сессии, сохраняя её контекст.
>>>>>>> 98bb467 (Release DewVPS Studio 0.6.0)

- Выполнение shell-команд на удалённом сервере через SSH.
- Отображение вывода команд в рабочей области приложения.
- Работа с терминальной сессией в составе текущего подключения к серверу.

### Персонализация интерфейса

- Английский и русский языки интерфейса.
- Тёмная и светлая темы оформления.
- Выбор акцентного цвета.
- Настраиваемые размеры файловой панели, редактора и терминала.
- Сохранение пользовательских предпочтений между запусками.

### Обновления приложения

Установленная версия приложения может проверять наличие новых стабильных выпусков в официальном GitHub-репозитории. Проверка выполняется один раз при запуске и имеет ограниченное время ожидания. Если обновления нет, проверка завершается без фонового опроса и бесконечных повторов.

При обнаружении более новой версии пакет загружается и обрабатывается средствами Velopack. Применение подготовленного обновления выполняется после подтверждения перезапуска либо при следующем запуске приложения.

## Безопасность

- Пароли и парольные фразы SSH-ключей защищаются средствами Windows DPAPI в контексте текущего пользователя.
- Секреты не сохраняются в открытом виде в файле профилей серверов.
- Новый SSH host key требует проверки и явного подтверждения отпечатка.
- Если закреплённый отпечаток сервера изменился, подключение блокируется до проверки причины изменения.
- Приложение запускается с правами текущего пользователя и не требует постоянного повышения привилегий.
- Обновления распространяются как пакеты релизов, а не путём копирования случайных файлов из исходной ветки репозитория.

## Технологии

| Компонент | Технология |
|---|---|
| Язык разработки | C# |
| Платформа | .NET |
| Интерфейс | Avalonia UI |
| Редактор | AvaloniaEdit и TextMate |
| SSH и SFTP | SSH.NET |
| Защита локальных секретов | Windows DPAPI |
| Установка и обновления | Velopack |

## Установка

Готовые установочные пакеты публикуются в разделе [GitHub Releases](https://github.com/Dark-Developer-c/VPS-Studio/releases).

Скачайте установщик для Windows и следуйте инструкциям мастера установки. Для получения обновлений используйте установленную сборку приложения.

## Сборка из исходного кода

### Требования

- Windows x64.
- .NET SDK.
- Доступ к интернету для восстановления NuGet-пакетов.

### Запуск проекта

Откройте PowerShell в корневой папке репозитория и выполните:

```powershell
dotnet restore .\VPSStudio.sln
dotnet run --project .\src\VPSStudio\VPSStudio.csproj
```

### Сборка установщика

Для создания локального установочного пакета выполните:

```powershell
Set-ExecutionPolicy -Scope Process -ExecutionPolicy Bypass -Force
.\package-win-x64.ps1
```

Сформированные установочные и обновляющие пакеты размещаются в каталоге `Releases`.

## Локальные данные

Профили серверов и зашифрованные секреты хранятся отдельно от файлов приложения:

| Данные | Расположение |
|---|---|
| Профили серверов | `%APPDATA%\VPSStudio\servers.json` |
| Зашифрованные учётные данные | `%APPDATA%\VPSStudio\secrets\` |
| Настройки интерфейса | `%APPDATA%\DewVPS Studio\preferences.json` |

Защищённые DPAPI-данные привязаны к текущей учётной записи Windows. Простое копирование папки секретов на другой компьютер или в другой профиль Windows не переносит возможность расшифровки.

## Текущие ограничения

DewVPS Studio развивается как единая среда администрирования серверов. Некоторые функции пока имеют ограниченный объём:

- Терминал выполняет команды через SSH pseudo-terminal, но пока не является полноценным эмулятором xterm/VT. Интерактивные полноэкранные программы, полный набор ANSI-возможностей и обработка всех специальных клавиш могут работать некорректно.
- Передача файлов между локальным компьютером и сервером, переименование и drag-and-drop пока не реализованы.
- Удаление директорий ограничено пустыми папками; рекурсивное удаление дерева не выполняется.
- Редактор предназначен для текстовых документов. Бинарные файлы не редактируются.
- Для внешнего форматирования требуется самостоятельная установка соответствующих CLI-инструментов.

---

<div align="center">

**DewVPS Studio**  
Управление серверами, файлами и конфигурациями — в едином рабочем пространстве.

</div>


## Server configuration portability

DewVPS Studio supports encrypted export and import of server profiles. Passwords and SSH key passphrases are encrypted in portable `.dewvps` bundles using a passphrase-protected AES-256-GCM envelope. When imported, credentials are stored again with Windows DPAPI for the current user. SSH private-key files are not included in a bundle.

## Terminal and SFTP improvements

Press Enter to execute terminal input; use Ctrl+Enter to insert a line. The Run button invokes the same execution path. Multi-line shell scripts are sent through the active interactive SSH shell. Common ANSI SGR terminal colors are rendered in the output, including 16-color, 256-color and true-color sequences. The terminal is a shell-stream view, not a complete VT/xterm emulator; some full-screen TUI applications may not render correctly. The SFTP explorer supports uploading, downloading, deleting, creating and renaming remote files and folders. Saved server profiles can be removed from the server list with the inline remove action, the toolbar action, or the Delete key when the list is focused.

The workspace supports resizable window dimensions, a draggable server/files divider, a draggable explorer/editor divider and a draggable editor/terminal divider. Window size and panel proportions are saved between runs.

## Code signing

Release artifacts can be Authenticode-signed when a trusted code-signing certificate is configured. See `docs/RELEASES_AND_SIGNING.md`. No signing certificate or private key is included in this repository.


## Server profile management

- Add and remove saved SSH server profiles.
- Export/import encrypted server bundles using a passphrase so profiles can be moved between Windows computers.
- Passwords are protected locally with Windows DPAPI; exported bundles use authenticated encryption.

## Remote file operations

- Browse remote directories over SFTP.
- Create, rename and delete remote files and folders.
- Upload multiple files from Windows Explorer and download selected files.

## Terminal

- Press **Enter** to execute the command or the complete pasted script.
- Press **Ctrl+Enter** to insert a new line while composing a multi-line script.
- ANSI terminal colors are rendered in the output panel.

## Code signing

Public releases can be Authenticode-signed when a trusted publisher certificate is configured. See [docs/CODE_SIGNING.md](docs/CODE_SIGNING.md). The source repository intentionally does not include a certificate or private key.
