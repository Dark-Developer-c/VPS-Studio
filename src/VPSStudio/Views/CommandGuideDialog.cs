using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using VPSStudio.Services;

namespace VPSStudio.Views;

public sealed class CommandGuideDialog : Window
{
    private sealed record GuideEntry(string Category, string TitleEn, string TitleRu,
        string DescriptionEn, string DescriptionRu, string Command,
        string? NoteEn = null, string? NoteRu = null, bool Risky = false);

    private static readonly string[] Categories = ["All", "Git", "Docker", "NGINX", "NPM"];
    private readonly StackPanel _entriesHost = new() { Spacing = 0 };
    private readonly TextBox _search = new() { MinHeight = 38 };
    private readonly TextBlock _count = new() { FontSize = 11 };
    private readonly TextBlock _status = new() { FontSize = 11 };
    private readonly Dictionary<string, Button> _categoryButtons = new(StringComparer.OrdinalIgnoreCase);
    private string _activeCategory;
    private readonly bool _isRussian;
    private static readonly IReadOnlyList<GuideEntry> Entries = BuildEntries();

    private CommandGuideDialog(string initialCategory)
    {
        _isRussian = UiLocalization.IsRussian;
        _activeCategory = Categories.Contains(initialCategory, StringComparer.OrdinalIgnoreCase) ? initialCategory : "All";
        Title = _isRussian ? "Справочник команд · DewVPS Studio" : "Command reference · DewVPS Studio";
        Width = 1040;
        Height = 780;
        MinWidth = 820;
        MinHeight = 610;
        CanResize = true;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = Brush.Parse("#0B0B10");
        Foreground = Brush.Parse("#F3EDF0");
        Content = BuildLayout();
        _search.TextChanged += (_, _) => RenderEntries();
        AddHandler(InputElement.KeyDownEvent, OnDialogKeyDown, RoutingStrategies.Tunnel);
        SelectCategory(_activeCategory);
    }

    private Control BuildLayout()
    {
        var root = new Grid { RowDefinitions = new RowDefinitions("Auto,*"), Margin = new Thickness(20), RowSpacing = 16 };
        var header = new Border
        {
            Background = Brush.Parse("#171218"), BorderBrush = Brush.Parse("#3B2630"),
            BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(14), Padding = new Thickness(18, 15)
        };
        var headerGrid = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"), ColumnSpacing = 13 };
        var logo = new Border
        {
            Width = 42, Height = 42, CornerRadius = new CornerRadius(12),
            Background = new LinearGradientBrush
            {
                StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative),
                EndPoint = new RelativePoint(1, 1, RelativeUnit.Relative),
                GradientStops = new GradientStops
                {
                    new GradientStop(Color.Parse("#D94C61"), 0),
                    new GradientStop(Color.Parse("#652238"), 1)
                }
            },
            Child = new TextBlock
            {
                Text = "D", FontSize = 24, FontWeight = FontWeight.Bold, Foreground = Brushes.White,
                HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center
            }
        };
        headerGrid.Children.Add(logo);

        var heading = new StackPanel { Spacing = 3, VerticalAlignment = VerticalAlignment.Center };
        heading.Children.Add(new TextBlock
        {
            Text = _isRussian ? "Практический справочник администратора" : "Administrator command handbook",
            FontSize = 19, FontWeight = FontWeight.SemiBold, Foreground = Brush.Parse("#F7EFF2")
        });
        heading.Children.Add(new TextBlock
        {
            Text = _isRussian
                ? "Git · Docker · NGINX · NPM  |  Команды, примеры и сценарии развёртывания"
                : "Git · Docker · NGINX · NPM  |  Commands, examples and deployment workflows",
            FontSize = 11, Foreground = Brush.Parse("#A9929A")
        });
        Grid.SetColumn(heading, 1);
        headerGrid.Children.Add(heading);

        var close = new Button
        {
            Content = "✕", Width = 36, Height = 36, MinWidth = 36, Classes = { "quiet" },
            VerticalAlignment = VerticalAlignment.Center
        };
        ToolTip.SetTip(close, _isRussian ? "Закрыть (Esc)" : "Close (Esc)");
        close.Click += (_, _) => Close();
        Grid.SetColumn(close, 2);
        headerGrid.Children.Add(close);
        header.Child = headerGrid;
        root.Children.Add(header);

        var body = new Grid { ColumnDefinitions = new ColumnDefinitions("190,*"), ColumnSpacing = 14 };
        Grid.SetRow(body, 1);
        root.Children.Add(body);

        var navigation = new Border
        {
            Background = Brush.Parse("#141116"), BorderBrush = Brush.Parse("#30242B"),
            BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(13), Padding = new Thickness(11)
        };
        var navigationStack = new StackPanel { Spacing = 7 };
        navigationStack.Children.Add(new TextBlock
        {
            Text = _isRussian ? "РАЗДЕЛЫ" : "LIBRARIES", FontSize = 10, FontWeight = FontWeight.Bold,
            Foreground = Brush.Parse("#9F858E"), Margin = new Thickness(8, 5, 0, 7)
        });

        foreach (var category in Categories)
        {
            var button = new Button
            {
                Content = CategoryLabel(category), HorizontalContentAlignment = HorizontalAlignment.Left,
                HorizontalAlignment = HorizontalAlignment.Stretch, MinHeight = 39,
                Padding = new Thickness(11, 8), Background = Brushes.Transparent,
                BorderBrush = Brushes.Transparent, Foreground = Brush.Parse("#CDBFC4")
            };
            button.Click += (_, _) => SelectCategory(category);
            _categoryButtons[category] = button;
            navigationStack.Children.Add(button);
        }

        navigationStack.Children.Add(new Border
        {
            Height = 1, Background = Brush.Parse("#30242B"), Margin = new Thickness(3, 10)
        });
        navigationStack.Children.Add(new TextBlock
        {
            Text = _isRussian ? "БЫСТРЫЙ ДОСТУП" : "QUICK ACCESS", FontSize = 10,
            FontWeight = FontWeight.Bold, Foreground = Brush.Parse("#9F858E"),
            Margin = new Thickness(8, 3, 0, 4)
        });
        navigationStack.Children.Add(ShortcutRow("Ctrl + G", "Git"));
        navigationStack.Children.Add(ShortcutRow("Ctrl + D", "Docker"));
        navigationStack.Children.Add(ShortcutRow("Ctrl + N", "NGINX"));
        navigationStack.Children.Add(ShortcutRow("Ctrl + N, P", "NPM"));

        var tip = new Border
        {
            Background = Brush.Parse("#1D171B"), BorderBrush = Brush.Parse("#4A2934"),
            BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(9),
            Padding = new Thickness(10), Margin = new Thickness(2, 13, 2, 0),
            Child = new TextBlock
            {
                Text = _isRussian
                    ? "Подсказка: команды можно копировать кнопкой. Перед изменением конфигурации проверяйте её синтаксис."
                    : "Tip: copy commands with the button. Validate configuration syntax before applying changes.",
                TextWrapping = TextWrapping.Wrap, FontSize = 10, LineHeight = 15,
                Foreground = Brush.Parse("#BFAEB4")
            }
        };
        navigationStack.Children.Add(tip);
        navigation.Child = navigationStack;
        body.Children.Add(navigation);

        var content = new Grid { RowDefinitions = new RowDefinitions("Auto,*,Auto"), RowSpacing = 10 };
        Grid.SetColumn(content, 1);
        body.Children.Add(content);

        var searchPanel = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), ColumnSpacing = 10 };
        _search.PlaceholderText = _isRussian ? "Поиск команды, задачи или параметра…" : "Search commands, tasks or options…";
        searchPanel.Children.Add(_search);
        _count.VerticalAlignment = VerticalAlignment.Center;
        _count.Foreground = Brush.Parse("#9F858E");
        Grid.SetColumn(_count, 1);
        searchPanel.Children.Add(_count);
        content.Children.Add(searchPanel);

        var listBorder = new Border
        {
            Background = Brush.Parse("#100E13"), BorderBrush = Brush.Parse("#30242B"),
            BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(13), Padding = new Thickness(13)
        };
        var scroll = new ScrollViewer
        {
            Content = _entriesHost,
            VerticalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled
        };
        listBorder.Child = scroll;
        Grid.SetRow(listBorder, 1);
        content.Children.Add(listBorder);

        var footer = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), ColumnSpacing = 8 };
        footer.Children.Add(new TextBlock
        {
            Text = _isRussian
                ? "Ctrl+N → затем P: нажмите P в течение 0,8 секунды для открытия NPM. Esc — закрыть."
                : "Ctrl+N → then P: press P within 0.8 seconds to open NPM. Esc closes this window.",
            FontSize = 10, Foreground = Brush.Parse("#8F7B83"),
            VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap
        });
        _status.Text = _isRussian ? "Готово" : "Ready";
        _status.Foreground = Brush.Parse("#78C59A");
        _status.VerticalAlignment = VerticalAlignment.Center;
        Grid.SetColumn(_status, 1);
        footer.Children.Add(_status);
        Grid.SetRow(footer, 2);
        content.Children.Add(footer);
        return root;
    }

    private Control ShortcutRow(string keys, string name)
    {
        var row = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*"), ColumnSpacing = 8, Margin = new Thickness(5, 4) };
        row.Children.Add(new Border
        {
            Background = Brush.Parse("#282027"), BorderBrush = Brush.Parse("#52303B"),
            BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(5), Padding = new Thickness(5, 3),
            Child = new TextBlock { Text = keys, FontSize = 9, FontWeight = FontWeight.SemiBold, Foreground = Brush.Parse("#E79AAA") }
        });
        var label = new TextBlock { Text = name, FontSize = 11, Foreground = Brush.Parse("#C7B9BE"), VerticalAlignment = VerticalAlignment.Center };
        Grid.SetColumn(label, 1);
        row.Children.Add(label);
        return row;
    }

    private string CategoryLabel(string category) => category switch
    {
        "All" => _isRussian ? "⌘  Все команды" : "⌘  All commands",
        "Git" => "⑂  Git",
        "Docker" => "▣  Docker",
        "NGINX" => "◈  NGINX",
        "NPM" => "◉  NPM",
        _ => category
    };

    private void SelectCategory(string category)
    {
        _activeCategory = category;
        foreach (var pair in _categoryButtons)
        {
            var selected = string.Equals(pair.Key, category, StringComparison.OrdinalIgnoreCase);
            pair.Value.Background = selected ? Brush.Parse("#39212B") : Brushes.Transparent;
            pair.Value.BorderBrush = selected ? Brush.Parse("#7B3447") : Brushes.Transparent;
            pair.Value.Foreground = selected ? Brush.Parse("#FFE8ED") : Brush.Parse("#CDBFC4");
        }
        RenderEntries();
    }

    private void RenderEntries()
    {
        _entriesHost.Children.Clear();
        var query = (_search.Text ?? string.Empty).Trim();
        IEnumerable<GuideEntry> filtered = Entries;
        if (!string.Equals(_activeCategory, "All", StringComparison.OrdinalIgnoreCase))
            filtered = filtered.Where(entry => string.Equals(entry.Category, _activeCategory, StringComparison.OrdinalIgnoreCase));

        if (!string.IsNullOrWhiteSpace(query))
        {
            filtered = Entries.Where(entry =>
                Contains(entry.Category, query) || Contains(entry.TitleEn, query) ||
                Contains(entry.TitleRu, query) || Contains(entry.DescriptionEn, query) ||
                Contains(entry.DescriptionRu, query) || Contains(entry.Command, query) ||
                Contains(entry.NoteEn ?? string.Empty, query) || Contains(entry.NoteRu ?? string.Empty, query));
        }

        var entries = filtered.ToList();
        _count.Text = _isRussian ? entries.Count + " команд" : entries.Count + " commands";
        if (entries.Count == 0)
        {
            _entriesHost.Children.Add(new TextBlock
            {
                Text = _isRussian ? "Ничего не найдено. Измените поисковый запрос." : "No matching commands. Try another search.",
                FontSize = 13, Foreground = Brush.Parse("#A9929A"), Margin = new Thickness(6, 12)
            });
            return;
        }

        foreach (var entry in entries)
            _entriesHost.Children.Add(BuildEntryCard(entry));
    }

    private static bool Contains(string source, string query)
        => source.Contains(query, StringComparison.OrdinalIgnoreCase);

    private Control BuildEntryCard(GuideEntry entry)
    {
        var cardContent = new StackPanel { Spacing = 9 };
        var titleGrid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), ColumnSpacing = 10 };
        var titleStack = new StackPanel { Spacing = 3 };
        titleStack.Children.Add(new TextBlock
        {
            Text = _isRussian ? entry.TitleRu : entry.TitleEn, FontSize = 13,
            FontWeight = FontWeight.SemiBold, Foreground = Brush.Parse("#F1E8EC"), TextWrapping = TextWrapping.Wrap
        });
        titleStack.Children.Add(new TextBlock
        {
            Text = entry.Category, FontSize = 9, FontWeight = FontWeight.Bold,
            Foreground = Brush.Parse(entry.Category == "Docker" ? "#8FCAA8" : "#D27B8B")
        });
        titleGrid.Children.Add(titleStack);

        var copy = new Button
        {
            Content = _isRussian ? "Копировать" : "Copy", Classes = { "primary" },
            MinWidth = 86, VerticalAlignment = VerticalAlignment.Center, Padding = new Thickness(9, 5)
        };
        copy.Click += async (_, _) => await CopyCommandAsync(entry.Command);
        Grid.SetColumn(copy, 1);
        titleGrid.Children.Add(copy);
        cardContent.Children.Add(titleGrid);

        cardContent.Children.Add(new TextBlock
        {
            Text = _isRussian ? entry.DescriptionRu : entry.DescriptionEn, FontSize = 11,
            LineHeight = 16, TextWrapping = TextWrapping.Wrap, Foreground = Brush.Parse("#BEADB4")
        });

        var code = new Border
        {
            Background = Brush.Parse("#0B0A0E"), BorderBrush = Brush.Parse("#30232A"),
            BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8), Padding = new Thickness(11, 9),
            Child = new TextBlock
            {
                Text = entry.Command, FontFamily = new FontFamily("Consolas"),
                FontSize = 11, Foreground = Brush.Parse("#E2C8D0"), TextWrapping = TextWrapping.Wrap
            }
        };
        cardContent.Children.Add(code);

        var note = _isRussian ? entry.NoteRu : entry.NoteEn;
        if (!string.IsNullOrWhiteSpace(note))
        {
            cardContent.Children.Add(new TextBlock
            {
                Text = (entry.Risky ? (_isRussian ? "⚠ ВНИМАНИЕ: " : "⚠ CAUTION: ") : (_isRussian ? "Примечание: " : "Note: ")) + note,
                FontSize = 10, LineHeight = 15, TextWrapping = TextWrapping.Wrap,
                Foreground = Brush.Parse(entry.Risky ? "#E5A06D" : "#8FCAA8")
            });
        }

        return new Border
        {
            Background = Brush.Parse("#17141A"),
            BorderBrush = Brush.Parse(entry.Risky ? "#59402E" : "#30242C"),
            BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(11),
            Padding = new Thickness(13), Margin = new Thickness(0, 0, 0, 10), Child = cardContent
        };
    }

    private async Task CopyCommandAsync(string command)
    {
        try
        {
            var clipboard = TopLevel.GetTopLevel(this)?.Clipboard;
            if (clipboard is null)
            {
                _status.Text = _isRussian ? "Буфер обмена недоступен" : "Clipboard unavailable";
                return;
            }
            await clipboard.SetTextAsync(command);
            _status.Text = _isRussian ? "Команда скопирована" : "Command copied";
        }
        catch
        {
            _status.Text = _isRussian ? "Не удалось скопировать" : "Copy failed";
        }
    }

    private void OnDialogKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            e.Handled = true;
            Close();
        }
    }

    public static Task ShowAsync(Window owner, string initialCategory = "All")
    {
        var dialog = new CommandGuideDialog(initialCategory);
        return dialog.ShowDialog(owner);
    }

    private static IReadOnlyList<GuideEntry> BuildEntries()
    {
        var entries = new List<GuideEntry>();
        void Add(string category, string en, string ru, string descEn, string descRu, string command,
            string? noteEn = null, string? noteRu = null, bool risky = false)
            => entries.Add(new GuideEntry(category, en, ru, descEn, descRu, command, noteEn, noteRu, risky));

        // Git: local workflow, branches, collaboration and release management.
        Add("Git", "Inspect the working tree", "Проверить состояние проекта",
            "Shows changed, staged and untracked files before you commit or publish.",
            "Показывает изменённые, подготовленные и новые файлы перед коммитом или публикацией.",
            "git status --short --branch");
        Add("Git", "Review the exact changes", "Посмотреть изменения",
            "Review unstaged changes and then inspect the staged patch.",
            "Проверяет незакоммиченные изменения, затем показывает подготовленный патч.",
            "git diff\n# staged changes:\ngit diff --staged");
        Add("Git", "Create a feature branch", "Создать ветку для задачи",
            "Create an isolated branch from the current HEAD before implementing a feature.",
            "Создаёт отдельную ветку от текущего коммита перед реализацией функции.",
            "git switch -c feature/short-description");
        Add("Git", "List and switch branches", "Просмотреть и переключить ветки",
            "List local and remote branches, then switch to an existing branch.",
            "Показывает локальные и удалённые ветки, затем переключает на выбранную.",
            "git branch -a\ngit switch Main");
        Add("Git", "Stage selected files", "Добавить файлы в коммит",
            "Stage all changes, or replace the dot with selected paths.",
            "Добавляет все изменения в индекс. Вместо точки можно указать отдельные пути.",
            "git add .\n# or:\ngit add src/VPSStudio/Views/MainWindow.axaml");
        Add("Git", "Commit a finished change", "Зафиксировать изменения",
            "Create a local commit with a short, descriptive message.",
            "Создаёт локальный коммит с кратким и понятным описанием.",
            "git commit -m \"Add deployment command guide\"");
        Add("Git", "Pull with rebase", "Получить изменения через rebase",
            "Fetch remote changes and replay local commits on top of the updated branch.",
            "Получает изменения из удалённой ветки и переносит локальные коммиты поверх неё.",
            "git pull --rebase origin Main",
            "Resolve conflicts, stage the resolved files, then run: git rebase --continue.",
            "При конфликтах исправьте файлы, добавьте их через git add, затем выполните git rebase --continue.");
        Add("Git", "Push a new branch", "Отправить новую ветку",
            "Publish your branch and set its upstream for future pushes.",
            "Публикует ветку и задаёт upstream для последующих отправок.",
            "git push -u origin feature/short-description");
        Add("Git", "Push the current branch", "Отправить текущую ветку",
            "Send committed changes to the configured upstream branch.",
            "Отправляет закоммиченные изменения в настроенную upstream-ветку.",
            "git push");
        Add("Git", "View compact commit history", "Посмотреть историю коммитов",
            "Displays a compact graph with branches, tags and commit messages.",
            "Показывает граф коммитов, ветки, теги и сообщения.",
            "git log --oneline --graph --decorate --all");
        Add("Git", "Inspect a commit", "Изучить конкретный коммит",
            "Show files and changes introduced by a commit. HEAD means the current commit.",
            "Показывает файлы и изменения конкретного коммита. HEAD — текущий коммит.",
            "git show --stat HEAD\ngit show HEAD");
        Add("Git", "Download remote branches", "Обновить сведения об удалённых ветках",
            "Update remote-tracking references without merging anything into your branch.",
            "Обновляет сведения об удалённых ветках без слияния в текущую ветку.",
            "git fetch --all --prune");
        Add("Git", "Undo staging but keep file edits", "Убрать файлы из индекса",
            "Unstage everything while preserving the working-tree changes.",
            "Убирает все файлы из индекса, сохраняя изменения на диске.",
            "git restore --staged .");
        Add("Git", "Discard edits in one file", "Отменить изменения одного файла",
            "Restore one file from the index. This discards its uncommitted edits.",
            "Восстанавливает файл из индекса. Незакоммиченные изменения этого файла будут потеряны.",
            "git restore -- src/path/to/file.cs",
            "Review the file first with git diff. This cannot recover edits that were never committed.",
            "Сначала проверьте файл через git diff. Изменения, которые не были закоммичены, восстановить не получится.", true);
        Add("Git", "Temporarily save work", "Временно отложить изменения",
            "Stash local edits, including untracked files, and restore them later.",
            "Временно сохраняет локальные изменения, включая новые файлы, чтобы вернуть их позже.",
            "git stash push -u -m \"work in progress\"\ngit stash list\ngit stash pop");
        Add("Git", "Create a release tag", "Создать тег релиза",
            "Create an annotated release tag and push it to trigger a tag-based release workflow.",
            "Создаёт аннотированный тег релиза и отправляет его, чтобы запустить workflow публикации.",
            "git tag -a v0.7.0 -m \"DewVPS Studio 0.7.0\"\ngit push origin v0.7.0",
            "Use a version that has not already been published. The current workflow may require signing secrets.",
            "Используйте версию, которая ещё не публиковалась. Текущий workflow проекта может требовать секреты подписи.");
        Add("Git", "Safely undo a published commit", "Безопасно отменить опубликованный коммит",
            "Create a new commit that reverses the selected commit without rewriting shared history.",
            "Создаёт новый коммит, отменяющий выбранный коммит, не переписывая общую историю.",
            "git revert <commit-sha>");
        Add("Git", "Compare local and remote branches", "Сравнить локальную и удалённую ветки",
            "See commits present on one side but not the other after fetching.",
            "Показывает коммиты, которые есть только с одной стороны, после git fetch.",
            "git fetch origin\ngit log --oneline --left-right Main...origin/Main");
        Add("Git", "Recover a commit reference", "Найти потерянный коммит",
            "Use the reflog to find recent HEAD positions after a mistaken reset or branch switch.",
            "Позволяет найти прежние положения HEAD после ошибочного reset или переключения ветки.",
            "git reflog --date=local");
        Add("Git", "Hard reset to a remote branch", "Жёстко синхронизировать ветку с сервером",
            "Make the local branch exactly match origin. Use only after backing up all needed work.",
            "Приводит локальную ветку в точное соответствие с origin. Перед этим сохраните нужные изменения.",
            "git fetch origin\ngit status\ngit branch backup-before-reset\ngit reset --hard origin/Main",
            "This permanently discards uncommitted work and local commits that are not on origin.",
            "Команда удаляет незакоммиченные изменения и локальные коммиты, которых нет в origin.", true);

        // Docker: image lifecycle, Compose deployments, logs, networking and storage.
        Add("Docker", "Check Docker engine", "Проверить Docker",
            "Verify that the Docker CLI can reach the running engine and inspect host details.",
            "Проверяет доступность Docker Engine и показывает сведения о сервере.",
            "docker version\ndocker info");
        Add("Docker", "List running containers", "Посмотреть работающие контейнеры",
            "Show running containers, their ports, names and status. Add -a to include stopped containers.",
            "Показывает контейнеры, порты, имена и состояние. Ключ -a включает остановленные.",
            "docker ps\ndocker ps -a");
        Add("Docker", "List local images", "Посмотреть образы",
            "Show downloaded or built images and their sizes.",
            "Показывает скачанные и собранные образы и их размер.",
            "docker image ls");
        Add("Docker", "Validate Compose configuration", "Проверить docker compose",
            "Render and validate the Compose model before starting or updating the stack.",
            "Проверяет и выводит итоговую конфигурацию Compose до запуска или обновления стека.",
            "docker compose config");
        Add("Docker", "Start or rebuild the stack", "Собрать и запустить стек",
            "Build images from the current source and start services in detached mode.",
            "Собирает образы из текущего исходного кода и запускает сервисы в фоне.",
            "docker compose up -d --build");
        Add("Docker", "Deploy an updated image", "Развернуть обновлённый образ",
            "Pull updated images from the configured registry and recreate services.",
            "Скачивает новые образы из настроенного реестра и пересоздаёт сервисы.",
            "docker compose pull\ndocker compose up -d");
        Add("Docker", "List Compose services", "Посмотреть сервисы Compose",
            "Show service state, container names, ports and health status.",
            "Показывает состояние сервисов, контейнеры, порты и health status.",
            "docker compose ps");
        Add("Docker", "Follow service logs", "Следить за логами сервиса",
            "Stream recent logs for one service. Replace app with the service name from Compose.",
            "Показывает новые и последние логи одного сервиса. Замените app на имя сервиса из Compose.",
            "docker compose logs -f --tail=200 app");
        Add("Docker", "Restart one service", "Перезапустить один сервис",
            "Restart a service without bringing the entire stack down.",
            "Перезапускает один сервис без остановки всего стека.",
            "docker compose restart app");
        Add("Docker", "Open a shell in a container", "Открыть оболочку контейнера",
            "Start an interactive shell inside a running container for diagnostics.",
            "Открывает интерактивную оболочку внутри работающего контейнера для диагностики.",
            "docker exec -it <container_name> sh\n# Try bash if the image includes it:\ndocker exec -it <container_name> bash");
        Add("Docker", "Inspect container details", "Изучить параметры контейнера",
            "Inspect environment, mounts, network attachments and runtime configuration.",
            "Показывает переменные окружения, тома, сети и параметры запуска.",
            "docker inspect <container_name>");
        Add("Docker", "Watch CPU and memory usage", "Наблюдать за ресурсами",
            "Live resource usage for running containers.",
            "Показывает потребление ресурсов работающими контейнерами в реальном времени.",
            "docker stats");
        Add("Docker", "Check disk usage", "Проверить занятое место",
            "Show space used by images, containers, local volumes and build cache.",
            "Показывает место, занятое образами, контейнерами, томами и build cache.",
            "docker system df\ndocker system df -v");
        Add("Docker", "Stop the Compose stack", "Остановить стек Compose",
            "Stop and remove the stack's containers and networks while preserving named volumes.",
            "Останавливает и удаляет контейнеры и сети стека, сохраняя именованные тома.",
            "docker compose down");
        Add("Docker", "View persistent volumes", "Посмотреть постоянные тома",
            "List and inspect volumes that may contain PostgreSQL, SQLite or uploaded application data.",
            "Показывает тома, в которых могут храниться PostgreSQL, SQLite и пользовательские данные.",
            "docker volume ls\ndocker volume inspect <volume_name>");
        Add("Docker", "Check published ports", "Проверить опубликованные порты",
            "Show port mappings for a container and detect conflicts with NGINX or other services.",
            "Показывает привязанные порты контейнера и помогает найти конфликты с NGINX и другими службами.",
            "docker port <container_name>\nss -tulpn");
        Add("Docker", "Remove unused resources", "Очистить неиспользуемые ресурсы",
            "Remove dangling images and stopped containers without touching named volumes.",
            "Удаляет неиспользуемые образы и остановленные контейнеры, не затрагивая именованные тома.",
            "docker system prune",
            "Avoid adding --volumes on a production server unless you have verified every volume. Do not use prune -a casually.",
            "Не добавляйте --volumes на рабочем сервере, пока не проверили каждый том. Не запускайте prune -a без необходимости.", true);
        Add("Docker", "Remove all Compose data", "Удалить стек вместе с данными",
            "The -v option deletes volumes declared by the Compose project and can erase databases and uploads.",
            "Ключ -v удаляет тома проекта Compose и может стереть базы данных и загруженные файлы.",
            "docker compose down -v",
            "Destructive: make and test backups first. Prefer plain docker compose down for normal maintenance.",
            "Опасно: сначала создайте и проверьте резервные копии. Для обычного обслуживания используйте docker compose down.", true);

        // NGINX: safe configuration, TLS, reverse proxy and shared-IP rate limits.
        Add("NGINX", "Test the configuration", "Проверить конфигурацию NGINX",
            "Always run this before reload or restart. It catches syntax errors without interrupting traffic.",
            "Всегда выполняйте перед reload или restart. Проверяет синтаксис без остановки трафика.",
            "sudo nginx -t");
        Add("NGINX", "Reload without dropping connections", "Применить конфигурацию без остановки",
            "Apply a valid configuration gracefully. Existing connections are handled by NGINX.",
            "Применяет корректную конфигурацию мягко, без принудительного разрыва существующих соединений.",
            "sudo nginx -t && sudo systemctl reload nginx");
        Add("NGINX", "Check service status", "Проверить состояние службы",
            "Inspect the NGINX systemd service and recent service messages.",
            "Показывает состояние службы NGINX и последние сообщения systemd.",
            "sudo systemctl status nginx --no-pager\nsudo journalctl -u nginx -n 100 --no-pager");
        Add("NGINX", "Find active virtual hosts", "Найти активные сайты",
            "List enabled site links and inspect the effective configuration.",
            "Показывает включённые сайты и итоговую конфигурацию NGINX.",
            "ls -la /etc/nginx/sites-enabled/\nsudo nginx -T");
        Add("NGINX", "Enable a website configuration", "Включить конфигурацию сайта",
            "Create a symlink from sites-available to sites-enabled, test, then reload.",
            "Создаёт ссылку из sites-available в sites-enabled, проверяет и применяет конфигурацию.",
            "sudo ln -s /etc/nginx/sites-available/example.com /etc/nginx/sites-enabled/example.com\nsudo nginx -t && sudo systemctl reload nginx",
            "Replace example.com with the actual configuration filename. Do not overwrite an existing link blindly.",
            "Замените example.com реальным именем файла конфигурации. Не перезаписывайте существующую ссылку вслепую.");
        Add("NGINX", "Reverse proxy to an app", "Настроить reverse proxy",
            "Typical HTTP reverse proxy block for a local application listening on port 8080.",
            "Типовой блок reverse proxy для приложения, доступного локально на порту 8080.",
            @"location / {
    proxy_pass http://127.0.0.1:8080;
    proxy_http_version 1.1;
    proxy_set_header Host $host;
    proxy_set_header X-Real-IP $remote_addr;
    proxy_set_header X-Forwarded-For $proxy_add_x_forwarded_for;
    proxy_set_header X-Forwarded-Proto $scheme;
}",
            "For WebSocket applications, also configure Upgrade and Connection headers in the location block.",
            "Для приложений с WebSocket дополнительно настройте заголовки Upgrade и Connection.");
        Add("NGINX", "Create a simple site block", "Создать конфигурацию домена",
            "HTTP virtual host for a static frontend built into a directory such as /var/www/example.com.",
            "HTTP virtual host для статического frontend в каталоге наподобие /var/www/example.com.",
            @"server {
    listen 80;
    server_name example.com www.example.com;
    root /var/www/example.com;
    index index.html;
    location / {
        try_files $uri $uri/ /index.html;
    }
}",
            "Replace the domain and document root. For a single-page app, the final index.html fallback is important.",
            "Замените домен и путь к сайту. Для SPA важен fallback на index.html.");
        Add("NGINX", "Read access and error logs", "Посмотреть access и error логи",
            "Follow live requests and errors. Site-specific log paths may be configured in each server block.",
            "Следит за запросами и ошибками в реальном времени. Пути логов сайта могут задаваться в server block.",
            "sudo tail -f /var/log/nginx/access.log\nsudo tail -f /var/log/nginx/error.log");
        Add("NGINX", "Search recent errors", "Найти недавние ошибки",
            "Find upstream failures, permission problems, missing files and rate-limit rejections.",
            "Ищет ошибки upstream, проблемы прав, отсутствующие файлы и срабатывания rate limit.",
            "sudo grep -Ei 'error|crit|upstream|limiting requests|permission denied' /var/log/nginx/error.log | tail -n 100");
        Add("NGINX", "Issue or renew a Let's Encrypt certificate", "Выпустить или обновить TLS-сертификат",
            "Use Certbot's NGINX plugin after DNS points to this host and ports 80/443 are reachable.",
            "Используйте плагин Certbot для NGINX после привязки DNS к серверу и открытия портов 80/443.",
            "sudo certbot --nginx -d example.com -d www.example.com\nsudo certbot renew --dry-run",
            "Do not run certificate issuance until the domain resolves to this server and the HTTP challenge can reach it.",
            "Не запускайте выпуск сертификата, пока домен не указывает на этот сервер и HTTP challenge недоступен.");
        Add("NGINX", "Inspect ports and listeners", "Проверить занятые порты",
            "Find which service binds TCP/UDP ports, useful when keeping an existing HTTPS listener on 443.",
            "Показывает, какая служба занимает TCP/UDP-порты. Полезно, чтобы не нарушить существующий HTTPS на 443.",
            "sudo ss -tulpn\nsudo lsof -i :443");
        Add("NGINX", "Check DNS and HTTP response", "Проверить DNS и HTTP",
            "Verify A/AAAA answers and inspect the response from a domain.",
            "Проверяет A/AAAA-записи и HTTP-ответ домена.",
            "dig +short A example.com\ndig +short AAAA example.com\ncurl -I https://example.com");
        Add("NGINX", "Set a rate-limit zone", "Настроить зону ограничения запросов",
            "Define a shared request zone in the http context of nginx.conf, not inside a server block.",
            "Определяет общую зону лимитирования в контексте http файла nginx.conf, а не внутри server block.",
            "limit_req_zone $binary_remote_addr zone=per_ip:10m rate=10r/s;",
            "The zone definition belongs inside http { }. Apply limit_req inside a server or location block.",
            "Определение зоны должно находиться внутри http { }. Директиву limit_req применяйте внутри server или location.");
        Add("NGINX", "Apply a rate limit to a location", "Применить rate limit к маршруту",
            "Apply the previously defined zone, allowing a small burst of requests.",
            "Применяет созданную ранее зону с небольшим допустимым всплеском запросов.",
            "location /api/ {\n    limit_req zone=per_ip burst=30 nodelay;\n    proxy_pass http://127.0.0.1:8080;\n}",
            "If many students share one public IP, per-IP limiting can affect an entire classroom. Tune or bypass only the intended location and validate the result.",
            "Если студенты используют один публичный IP, ограничение по IP затронет всю аудиторию. Настраивайте лимит только для нужного маршрута.");
        Add("NGINX", "Edit a site configuration", "Открыть конфигурацию для редактирования",
            "Open the site configuration in nano. Back up the file first if it is already in production.",
            "Открывает файл конфигурации сайта в nano. Перед изменениями на рабочем сервере создайте копию.",
            "sudo nano /etc/nginx/sites-available/example.com");
        Add("NGINX", "Check firewall rules", "Проверить firewall",
            "Inspect UFW status and allow standard web ports if they are intentionally used by this server.",
            "Показывает состояние UFW и позволяет открыть стандартные веб-порты, если они нужны этому серверу.",
            "sudo ufw status numbered\nsudo ufw allow 80/tcp\nsudo ufw allow 443/tcp",
            "Do not change VPN or application ports without checking the current server setup first.",
            "Не меняйте порты VPN и приложений, не проверив текущую конфигурацию сервера.", true);

        // NPM: Node Package Manager, frontend builds and Node-based deployment.
        Add("NPM", "What NPM is", "Что такое NPM",
            "NPM is the Node Package Manager: it installs JavaScript packages, manages package-lock.json and runs project scripts. It is not the same thing as PM2.",
            "NPM — Node Package Manager: он устанавливает JavaScript-пакеты, управляет package-lock.json и запускает скрипты проекта. Это не то же самое, что PM2.",
            "npm --help\nnpm help install\nnpm run");
        Add("NPM", "Check Node.js and npm versions", "Проверить версии Node.js и npm",
            "Confirm that the expected Node.js runtime and package manager are installed.",
            "Проверяет, что установлены ожидаемые версии Node.js и пакетного менеджера.",
            "node --version\nnpm --version");
        Add("NPM", "Install exact lockfile dependencies", "Установить зависимости строго по lock-файлу",
            "Use in CI or production deployments when package-lock.json is committed.",
            "Используйте в CI и при production-развёртывании, если package-lock.json находится в репозитории.",
            "npm ci");
        Add("NPM", "Install a runtime dependency", "Установить зависимость приложения",
            "Install a package and add it to dependencies in package.json.",
            "Устанавливает пакет и добавляет его в dependencies файла package.json.",
            "npm install package-name");
        Add("NPM", "Install a development dependency", "Установить зависимость для разработки",
            "Add a build tool, linter or test framework to devDependencies.",
            "Добавляет сборщик, линтер или тестовый инструмент в devDependencies.",
            "npm install --save-dev package-name");
        Add("NPM", "Run a project script", "Запустить скрипт проекта",
            "List available scripts, then run one declared under the scripts section of package.json.",
            "Показывает доступные скрипты, затем запускает скрипт из раздела scripts файла package.json.",
            "npm run\nnpm run dev");
        Add("NPM", "Build a production frontend", "Собрать frontend для production",
            "Typical Vite/React production build. The output folder is often dist/.",
            "Типовая production-сборка Vite/React. Результат обычно находится в каталоге dist/.",
            "npm ci\nnpm run build");
        Add("NPM", "Run tests and lint", "Запустить тесты и линтер",
            "Run project-defined test and lint scripts before publishing a release.",
            "Запускает тесты и линтер перед публикацией релиза.",
            "npm test\nnpm run lint",
            "A script must exist in package.json. Run npm run to see available names.",
            "Скрипт должен быть объявлен в package.json. Выполните npm run, чтобы увидеть доступные имена.");
        Add("NPM", "Remove a package", "Удалить пакет",
            "Uninstall a package from dependencies and update the lockfile.",
            "Удаляет пакет из зависимостей и обновляет lock-файл.",
            "npm uninstall package-name");
        Add("NPM", "List installed top-level packages", "Посмотреть установленные зависимости",
            "Show direct dependencies and their installed versions.",
            "Показывает прямые зависимости и установленные версии.",
            "npm list --depth=0");
        Add("NPM", "Find outdated dependencies", "Найти устаревшие зависимости",
            "Compare installed package versions with the latest versions allowed by package.json.",
            "Сравнивает установленные версии пакетов с актуальными версиями, допустимыми package.json.",
            "npm outdated");
        Add("NPM", "Update compatible dependencies", "Обновить совместимые зависимости",
            "Update dependencies within the version ranges declared in package.json.",
            "Обновляет зависимости в пределах диапазонов версий, заданных в package.json.",
            "npm update",
            "Review the lockfile diff and run tests before deployment.",
            "Проверьте изменения lock-файла и запустите тесты перед развёртыванием.");
        Add("NPM", "Audit known vulnerabilities", "Проверить известные уязвимости",
            "Inspect the dependency vulnerability report and recommended remediation.",
            "Показывает отчёт об уязвимостях зависимостей и способы устранения.",
            "npm audit");
        Add("NPM", "Attempt a compatible security fix", "Попробовать исправить уязвимости",
            "Apply fixes that npm considers compatible with the current dependency ranges.",
            "Применяет исправления, которые npm считает совместимыми с текущими диапазонами версий.",
            "npm audit fix",
            "Review package.json and package-lock.json after this command. Do not use --force blindly.",
            "После команды проверьте package.json и package-lock.json. Не используйте --force без анализа.", true);
        Add("NPM", "Verify and clean npm cache", "Проверить кэш npm",
            "Verify cache integrity. Clean it only when troubleshooting a confirmed cache issue.",
            "Проверяет целостность кэша. Очищайте его только при подтверждённой проблеме с кэшем.",
            "npm cache verify\n# only when needed:\nnpm cache clean --force");
        Add("NPM", "Start a production Node process", "Запустить Node-приложение",
            "Run the start script declared in package.json. For servers, prefer a process manager or a container.",
            "Запускает скрипт start из package.json. Для серверов предпочтительнее менеджер процессов или контейнер.",
            "npm start");
        Add("NPM", "Preview a built Vite site", "Проверить собранный Vite-сайт",
            "Serve the production build locally to verify output before uploading it to the VPS.",
            "Локально запускает production-сборку для проверки перед загрузкой на VPS.",
            "npm run preview");
        Add("NPM", "Install production-only dependencies", "Установить только production-зависимости",
            "Install packages needed at runtime without development dependencies.",
            "Устанавливает только зависимости, необходимые приложению во время работы.",
            "npm ci --omit=dev");
        Add("NPM", "Check package metadata and scripts", "Проверить package.json",
            "Print package metadata, scripts and dependency declarations.",
            "Выводит метаданные проекта, скрипты и объявленные зависимости.",
            "npm pkg get name version scripts dependencies");
        Add("NPM", "Deploy a Vite build to a web root", "Развернуть Vite-сборку в каталоге сайта",
            "Example deployment command after the build succeeds. Replace the path with the configured NGINX root.",
            "Пример развёртывания после успешной сборки. Замените путь на root, указанный в конфигурации NGINX.",
            "npm ci && npm run build\nsudo rsync -av --delete dist/ /var/www/example.com/",
            "The --delete option removes files in the destination that are absent from dist/. Verify the destination carefully before running it.",
            "Ключ --delete удаляет в каталоге назначения файлы, отсутствующие в dist/. Внимательно проверьте путь перед запуском.", true);

        return entries;
    }
}