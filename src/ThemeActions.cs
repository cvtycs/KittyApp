using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;

namespace BowCursor
{
    public partial class MainWindow
    {
        static readonly (string role, string name, string detail, Decorations option)[] choices = {
            ("cursor", "Курсоры", "Все 17 указателей", 0),
            ("pc", "Рабочий стол", "Системные значки", 0),
            ("folder", "Папки", "Личные каталоги", 0),
            ("chrome", "Ярлыки", "Выбор приложений", 0),
            ("explorer", "Проводник", "Рамка и Китти", Decorations.Explorer),
            ("settings", "Параметры", "Рамка и Китти", Decorations.Settings),
            ("store", "Microsoft Store", "Рамка и Китти", Decorations.Store),
            ("hub", "Панель задач", "Кружево и банты", Decorations.Taskbar)
        };
        readonly bool[] picked = new bool[choices.Length];
        Decorations WindowOptions => choices.Where((c,i) => picked[i]).Aggregate(Decorations.None, (all, c) => all | c.option);
        IconManager.Group Groups => section == Section.Icons ? IconManager.Group.All :
            (picked[1] ? IconManager.Group.Desktop : 0) | (picked[2] ? IconManager.Group.Folders : 0) |
            (picked[3] ? IconManager.Group.Shortcuts : 0);

        // Remember the last confirmed choices, including exclusions. This file
        // controls the preview only. Startup consent always comes from Windows.
        string SelectionPath => Path.Combine(Path.GetDirectoryName(preferences), "theme-selection.txt");
        string savedParts;
        Palette themeColor;
        readonly HashSet<string> skippedIcons = new HashSet<string>();
        static string IconId(string label) => Releases.Digest(Encoding.UTF8.GetBytes(label));

        void ReadSelection()
        {
            try
            {
                if (preferences == null || !File.Exists(SelectionPath) || new FileInfo(SelectionPath).Length > 1024 * 1024) return;
                var lines = File.ReadAllLines(SelectionPath);
                if (lines.Length < 2) return;
                var color = Palette.All.FirstOrDefault(p => p.Key == lines[0]);
                if (color != null && lines[1].Length == 4 && lines[1].All(c => c == '0' || c == '1'))
                {
                    themeColor = color;
                    savedParts = lines[1];
                }
                foreach (var id in lines.Skip(2).Where(id => id.Length == 71 && id.StartsWith("sha256:", StringComparison.Ordinal)))
                    skippedIcons.Add(id);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { }
        }

        bool SaveSelection()
        {
            if (preferences == null) return true;
            try
            {
                if (savedParts == null && skippedIcons.Count == 0)
                {
                    if (File.Exists(SelectionPath)) File.Delete(SelectionPath);
                    return true;
                }
                Directory.CreateDirectory(Path.GetDirectoryName(preferences));
                string data = string.Join("\n", new[] { themeColor?.Key ?? "", savedParts ?? "" }.Concat(skippedIcons));
                LocalFiles.AtomicWrite(SelectionPath, Encoding.UTF8.GetBytes(data), true);
                return true;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                Info("Не удалось запомнить выбор", "Изменения в Windows уже внесены. Список для следующего запуска сохранить не удалось.\n" + ex.Message);
                return false;
            }
        }

        void InitializeParts()
        {
            var options = companion.Options;
            if (savedParts != null)
            {
                for (int i = 0; i < savedParts.Length; i++) picked[i] = savedParts[i] == '1';
            }
            else
            {
                // Older versions saved the cursor scheme and icon journal separately.
                var groups = icons.AppliedGroups;
                bool first = desktop?.Active == null && groups == 0 && options == 0;
                picked[0] = first || desktop?.Active != null;
                picked[1] = first || groups.HasFlag(IconManager.Group.Desktop);
                picked[2] = first || groups.HasFlag(IconManager.Group.Folders);
                picked[3] = first || groups.HasFlag(IconManager.Group.Shortcuts);
            }
            for (int i = 4; i < choices.Length; i++)
                picked[i] = options.HasFlag(choices[i].option);
        }

        void SelectAllParts(object sender, RoutedEventArgs e) => ChooseAll(true);
        void ClearParts(object sender, RoutedEventArgs e) => ChooseAll(false);
        void ChooseAll(bool value)
        {
            for (int i = 0; i < picked.Length; i++) picked[i] = value;
            DrawParts();
        }

        Palette samplePalette;
        void DrawParts()
        {
            GalleryTitle.Text = "Что изменить";
            GalleryCount.Text = picked.Count(b => b) + " из " + picked.Length;
            Parts.Children.Clear();
            for (int i = 0; i < choices.Length; i++)
            {
                int index = i;
                var entry = choices[i];
                var row = new StackPanel { Orientation = Orientation.Horizontal, Width = 198 };
                row.Children.Add(new Image { Width = 42, Height = 42, Margin = new Thickness(0,0,10,0),
                    Source = i == 0 ? Role.All[0].Draw(selected) : IconArt.Preview(entry.role, selected, 48) });
                var label = new StackPanel { Width = 125, VerticalAlignment = VerticalAlignment.Center };
                label.Children.Add(new TextBlock { Text = entry.name, FontWeight = FontWeights.SemiBold });
                label.Children.Add(new TextBlock { Text = entry.detail, FontSize = 12, Margin = new Thickness(0,3,0,0),
                    FontWeight = FontWeights.Normal, Foreground = Ink.Color("#725A6D") });
                row.Children.Add(label);
                var tick = new Border { Width = 19, Height = 19, CornerRadius = new CornerRadius(7),
                    BorderBrush = picked[i] ? selected.Dark : Ink.Color("#DFD2DB"),
                    Background = picked[i] ? selected.Dark : Brushes.White, BorderThickness = new Thickness(1.4) };
                if (picked[i]) tick.Child = new System.Windows.Shapes.Path { Style = (Style)FindResource("Glyph"),
                    Data = (Geometry)FindResource("CheckIcon"), Stroke = Brushes.White, Width = 11, Height = 9, StrokeThickness = 2 };
                row.Children.Add(tick);
                var item = new Button { Style = (Style)FindResource("Secondary"), Content = row, Height = 82,
                    Margin = new Thickness(5,3,5,3), Padding = new Thickness(0), BorderThickness = new Thickness(picked[i] ? 1.6 : 1),
                    Background = picked[i] ? selected.Mist : Brushes.White,
                    BorderBrush = picked[i] ? selected.Main : Ink.Color("#EBDCE6") };
                AutomationProperties.SetName(item, entry.name + (picked[i] ? " · выбрано" : " · не выбрано"));
                item.Click += (_, __) => {
                    picked[index] = !picked[index];
                    DrawParts();
                    ((Button)Parts.Children[index]).Focus();
                };
                Parts.Children.Add(item);
            }
            if (samplePalette != selected)
            {
                TrimSample.Source = TaskbarTrim.Preview(selected, 934, 60, 300);
                BarApps.Children.Clear();
                var bow = Ink.Picture(selected, 18, 14, ink => ink.Bow(9, 7, 14, -20, true, 6));
                foreach (var role in new[] { "explorer", "chrome", "vscode", "telegram", "store", "settings" })
                {
                    var app = new Grid { Width = 49, Height = 48 };
                    app.Children.Add(new Image { Source = IconArt.Preview(role, selected, 34), Width = 33, Height = 33 });
                    app.Children.Add(new Image { Source = bow, Width = 18, Height = 14, Margin = new Thickness(3,3,0,0),
                        HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top });
                    BarApps.Children.Add(app);
                }
                samplePalette = selected;
            }
            DisplayIconStatus();
        }

        void DisplayIconStatus()
        {
            var active = icons.Active;
            string current = active?.Label ?? (icons.CanRestore ? "Доступно восстановление" : "Ваши иконки");
            if (WithCursors)
            {
                var pointer = desktop?.Active;
                current = active != null && active == pointer
                    ? active.Label + "  ·  " + desktop.Size + " px"
                    : (pointer?.Name ?? "Ваши курсоры") + "  +  " + (active?.Name ?? "ваши иконки");
                if (companion.Active != null) current += "  ·  Декор";
            }
            CurrentTheme.Text = current;
            CurrentTheme.ToolTip = current;
            RestoreButton.IsEnabled = icons.CanRestore || (WithCursors && (desktop?.CanRestore == true || companion.Active != null));
            RestoreButton.ToolTip = WithCursors ? "Восстановить иконки, курсоры и убрать декор" : "Восстановить только иконки";
            ApplyButton.IsEnabled = !WithCursors || (picked.Any(x => x) && (!picked[0] || desktop != null));
            ApplyLabel.Text = WithCursors ? "Применить тему" : "Применить иконки";
            ApplyButton.ToolTip = "Посмотреть список изменений перед установкой";
        }

        async Task ConfirmIcons()
        {
            if (busy) return;
            busy = true;
            Frame.IsEnabled = false;
            ApplyLabel.Text = "Проверяю…";
            try
            {
                var groups = Groups;
                var targets = groups == 0 ? Array.Empty<string>() : await Task.Run(() => icons.DescribeTargets(groups));
                Locations.Children.Clear();
                foreach (string text in targets)
                {
                    var item = new CheckBox { Content = new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, MaxWidth = 337 },
                        Tag = text, FontSize = 13, IsChecked = !skippedIcons.Contains(IconId(text)), Margin = new Thickness(0,4,0,4) };
                    Locations.Children.Add(item);
                }
                TargetScroll.ScrollToTop();
                TargetBox.Visibility = IconNote.Visibility = targets.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
                ConfirmSummary.Text = selected.Label + (WithCursors && picked[0] ? "  ·  17 курсоров, " + baseSize + " px" : "") +
                    (groups == 0 ? "" : "\nДоступно объектов для смены иконок — " + targets.Length + ".");
                var windows = WithCursors ? WindowOptions : Decorations.None;
                CompanionNote.Visibility = WithCursors && (windows != 0 || companion.Active != null) ? Visibility.Visible : Visibility.Collapsed;
                CompanionNote.Text = windows == 0 ? "Оформление окон и панели задач будет отключено." :
                    string.Join(", ", choices.Where(c => c.option != 0 && windows.HasFlag(c.option)).Select(c => c.name)) +
                    ".\nДля декора поверх Windows помощник KittyApp запустится сейчас и будет запускаться при входе. Невыбранный декор отключится. Отключить помощника можно в настройках.";
                ConfirmApply.Content = windows != 0 ? "Применить и включить помощника" : "Применить выбранное";
                ShowPanel(ConfirmPanel, "Что изменится в Windows");
            }
            catch (Exception ex) { Info("Не удалось проверить иконки", ex.Message); }
            finally
            {
                Frame.IsEnabled = true;
                busy = false;
                DisplayStatus();
                DialogClose.Focus();
            }
        }

        void SetTargets(object sender, RoutedEventArgs e)
        {
            foreach (CheckBox item in Locations.Children) item.IsChecked = sender == AllTargets;
        }

        async void ApplyConfirmed(object sender, RoutedEventArgs e)
        {
            if (busy || !WithIcons) return;
            var include = new HashSet<string>(Locations.Children.OfType<CheckBox>().Where(c => c.IsChecked == true)
                .Select(c => (string)c.Tag));
            var palette = selected;
            int size = baseSize, count = 0;
            bool theme = WithCursors, pointers = theme && picked[0];
            var windows = theme ? WindowOptions : Decorations.None;
            if (!pointers && windows == 0 && include.Count == 0)
            {
                ConfirmSummary.Text = "Выберите хотя бы один объект или вернитесь к набору.";
                return;
            }
            Dismiss(sender, e);
            bool success = await Perform("Применяю…", () =>
            {
                void ApplyIcons() { if (include.Count > 0) count = icons.ApplySelected(palette, include); }
                if (pointers) manager.Apply(palette, size, CursorFiles.Pack(palette), ApplyIcons);
                else ApplyIcons();
                if (theme)
                {
                    try
                    {
                        if (windows != 0) companion.Enable(palette, windows);
                        else if (companion.Active != null) companion.Disable();
                    }
                    catch (Exception ex)
                    {
                        throw new InvalidOperationException("Не удалось изменить декор. " + ex.Message +
                            (pointers || count > 0 ? "\nОстальные изменения применены. Их можно вернуть кнопкой «Вернуть прежние»." : ""), ex);
                    }
                }
            }, null);
            if (!success) return;
            if (theme)
            {
                themeColor = palette;
                savedParts = string.Concat(picked.Take(4).Select(value => value ? "1" : "0"));
            }
            foreach (CheckBox item in Locations.Children)
            {
                string key = IconId((string)item.Tag);
                if (item.IsChecked == true) skippedIcons.Remove(key);
                else skippedIcons.Add(key);
            }
            SavePreferences();
            if (SaveSelection() && !Overlay.IsVisible)
                Notify("Применено · " + palette.Name + (count > 0 ? " · обновлено значков — " + count : "") +
                    (include.Count > count ? " · пропущено — " + (include.Count - count) : ""));
        }

        async void StopDecorations(object sender, RoutedEventArgs e)
        {
            Dismiss(sender, e);
            await Perform("Отключаю…", companion.Disable, "Декор окон и панели задач отключён.");
            if (section == Section.Themes && !inHub) { InitializeParts(); DrawParts(); }
        }
    }
}
