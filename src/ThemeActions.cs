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
            ("folder", "Папки", "Обычные и личные", 0),
            ("chrome", "Ярлыки", "Выбор приложений", 0),
            ("explorer", "Проводник", "Рамка и Китти", Decorations.Explorer),
            ("settings", "Параметры", "Рамка и Китти", Decorations.Settings),
            ("store", "Microsoft Store", "Рамка и Китти", Decorations.Store),
            ("hub", "Панель задач", "Ярлыки и кружево", Decorations.Taskbar)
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
        Decorations surfaceChoice;
        Decorations AvailableSurfaces =>
            ((Groups & IconManager.Group.Shortcuts) != 0 ? Decorations.StartIcons | Decorations.TaskIcons : 0) |
            (WithCursors && picked[7] ? Decorations.TaskIcons : 0);
        Decorations CheckedSurfaces => AvailableSurfaces & (
            (StartTiles.IsChecked == true ? Decorations.StartIcons : 0) |
            (BarTiles.IsChecked == true ? Decorations.TaskIcons : 0));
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
                if (lines.Length >= 3)
                {
                    // The 0.5.2 taskbar and Explorer plates were enabled by
                    // default. Only restore an explicit new taskbar choice.
                    const string key = "overlays=";
                    string entry = lines[2];
                    if (entry.StartsWith(key, StringComparison.Ordinal) && int.TryParse(entry.Substring(key.Length), out int bits)
                        && (bits & ~(int)Decorations.Icons) == 0) surfaceChoice = (Decorations)bits;
                    else if (entry.StartsWith("shell=", StringComparison.Ordinal) && int.TryParse(entry.Substring(6), out bits)
                        && (bits & ~((int)Decorations.Icons | CompanionStartup.LegacyHome)) == 0)
                        surfaceChoice = (Decorations)bits & Decorations.StartIcons;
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
                if (savedParts == null && skippedIcons.Count == 0 && surfaceChoice == Decorations.None)
                {
                    if (File.Exists(SelectionPath)) File.Delete(SelectionPath);
                    return true;
                }
                Directory.CreateDirectory(Path.GetDirectoryName(preferences));
                string data = string.Join("\n", new[] { themeColor?.Key ?? "", savedParts ?? "", "overlays=" + (int)surfaceChoice }.Concat(skippedIcons));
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
                var selectedPart = picked[i];
                var symbol = new Image { HorizontalAlignment = HorizontalAlignment.Left,
                    Source = i == 0 ? Role.All[0].Draw(selected) : IconArt.Preview(entry.role, selected, 48) };
                symbol.SetResourceReference(WidthProperty, "PartIcon");
                symbol.SetResourceReference(HeightProperty, "PartIcon");
                var tick = new Border
                {
                    Width = 18, Height = 18, CornerRadius = new CornerRadius(6), HorizontalAlignment = HorizontalAlignment.Right,
                    BorderBrush = selectedPart ? BrushFor("Accent") : Ink.Color("#65636B"),
                    Background = selectedPart ? BrushFor("Accent") : Brushes.Transparent, BorderThickness = new Thickness(1)
                };
                if (selectedPart) tick.Child = new System.Windows.Shapes.Path { Style = (Style)FindResource("Glyph"),
                    Data = (Geometry)FindResource("CheckIcon"), Stroke = BrushFor("CanvasBrush"), Width = 11, Height = 9, StrokeThickness = 2,
                    HorizontalAlignment = HorizontalAlignment.Center };
                var header = new Grid();
                header.Children.Add(symbol);
                header.Children.Add(tick);
                var content = new StackPanel();
                content.Children.Add(header);
                content.Children.Add(new TextBlock { Text = entry.name, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0,4,0,1) });
                var description = new TextBlock { Text = entry.detail, FontSize = 12,
                    FontWeight = FontWeights.Normal, Foreground = BrushFor("Muted") };
                description.SetResourceReference(VisibilityProperty, "PartDetail");
                content.Children.Add(description);
                var item = new Button
                {
                    Style = (Style)FindResource("Part"), Content = content, ToolTip = entry.detail,
                    HorizontalContentAlignment = HorizontalAlignment.Stretch, Margin = new Thickness(4), Padding = new Thickness(13,0,13,0),
                    BorderThickness = new Thickness(1), Background = BrushFor(selectedPart ? "AccentWash" : "Surface"),
                    BorderBrush = BrushFor(selectedPart ? "Accent" : "Hairline")
                };
                HoverMotion(item);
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
                TrimSample.Source = TaskbarTrim.Preview(selected, 934, 60, replaceIcons: true);
                samplePalette = selected;
            }
            DisplayIconStatus();
        }

        void DisplayIconStatus()
        {
            var active = icons.Active ?? companion.IconColor ?? icons.FolderDefault;
            string current = active?.Label ?? (icons.CanRestore ? "Доступно восстановление" : "Ваши иконки");
            if (WithCursors)
            {
                var pointer = desktop?.Active;
                current = pointer == null && active == null ? "Исходные курсоры и значки" :
                    active != null && active == pointer
                    ? active.Label + "  ·  " + desktop.Size + " px"
                    : (pointer?.Name ?? "Ваши курсоры") + "  +  " + (active?.Name ?? "ваши иконки");
                if (companion.Active != null) current += "  ·  Декор";
            }
            CurrentTheme.Text = current;
            CurrentTheme.ToolTip = current;
            RestoreButton.IsEnabled = icons.CanRestore || icons.HasFolderDefault || companion.IconColor != null ||
                (WithCursors && (desktop?.CanRestore == true || companion.Active != null));
            RestoreButton.ToolTip = WithCursors ? "Восстановить иконки, курсоры и убрать декор" : "Восстановить только иконки";
            ApplyButton.IsEnabled = !WithCursors || (picked.Any(x => x) && (!picked[0] || desktop != null));
            ApplyLabel.Text = WithCursors ? "Применить тему" : "Применить иконки";
            ApplyButton.ToolTip = "Посмотреть список изменений перед установкой";
        }

        bool hadFolderDefault;

        async Task ConfirmIcons()
        {
            if (busy) return;
            busy = true;
            Frame.IsEnabled = false;
            ApplyLabel.Text = "Проверяю…";
            try
            {
                var groups = Groups;
                var targets = Array.Empty<string>();
                bool taskbar = WithCursors && picked[7];
                if (groups != 0 || taskbar) await RunSta(() => targets = icons.DescribeTargets(groups, taskbar));
                bool folders = groups.HasFlag(IconManager.Group.Folders);
                FolderDefaultBox.Visibility = folders ? Visibility.Visible : Visibility.Collapsed;
                FolderDefaultSample.Source = folders ? IconArt.Preview("folder", selected, 40) : null;
                hadFolderDefault = folders && icons.HasFolderDefault;
                FolderDefaultCheck.IsChecked = hadFolderDefault;
                FolderDefaultNote.Text = hadFolderDefault
                    ? "Снимите галочку для возврата прежнего значка на всём ПК. Windows запросит подтверждение."
                    : "Для всех пользователей и новых папок. Windows запросит подтверждение. Миниатюры сохранятся.";
                TargetScroll.MaxHeight = folders ? 135 : 176;
                Locations.Children.Clear();
                foreach (string text in targets)
                {
                    var item = new CheckBox { Content = new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap, MaxWidth = 337 },
                        Tag = text, FontSize = 13, IsChecked = !icons.NeedsOptIn(text) && !skippedIcons.Contains(IconId(text)), Margin = new Thickness(0,4,0,4) };
                    Locations.Children.Add(item);
                }
                TargetScroll.ScrollToTop();
                TargetBox.Visibility = targets.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
                IconNote.Visibility = targets.Length > 0 && groups.HasFlag(IconManager.Group.Shortcuts)
                    ? Visibility.Visible : Visibility.Collapsed;
                ConfirmSummary.Text = selected.Label + (WithCursors && picked[0] ? "  ·  17 курсоров, " + baseSize + " px" : "") +
                    (targets.Length == 0 ? "" : "\nЗначки из списка сохранятся без помощника.");
                var available = AvailableSurfaces;
                SurfaceBox.Visibility = available == 0 ? Visibility.Collapsed : Visibility.Visible;
                void Offer(CheckBox box, Decorations flag)
                {
                    box.Visibility = (available & flag) == 0 ? Visibility.Collapsed : Visibility.Visible;
                    box.IsChecked = (surfaceChoice & flag) != 0;
                    box.Click -= SurfaceChanged;
                    box.Click += SurfaceChanged;
                }
                Offer(StartTiles, Decorations.StartIcons);
                Offer(BarTiles, Decorations.TaskIcons);
                SurfaceChanged(null, null);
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

        void SurfaceChanged(object sender, RoutedEventArgs e)
        {
            var windows = WithCursors ? WindowOptions : Decorations.None;
            var surfaces = CheckedSurfaces;
            var enable = (windows | surfaces) != 0;
            bool updating = WithCursors ? companion.Active != null : companion.IconColor != null;
            CompanionNote.Visibility = enable || updating ? Visibility.Visible : Visibility.Collapsed;
            var parts = string.Join(", ", choices.Where(c => c.option != 0 && windows.HasFlag(c.option)).Select(c => c.name));
            CompanionNote.Text = !enable ? (WithCursors ? "Помощник будет отключён." : "Значки помощника будут скрыты.") :
                (parts.Length > 0 ? parts + ". " : "") + "Помощник запустится сейчас и при входе в Windows." +
                (surfaces == 0 ? "" : " Он рисует значки поверх кнопок, пока работает.");
            ConfirmApply.Content = enable ? "Применить и включить помощника" : "Применить выбранное";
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
            var surfaces = CheckedSurfaces;
            var available = AvailableSurfaces;
            var windows = (theme ? WindowOptions : Decorations.None) | surfaces;
            bool applyDefault = Groups.HasFlag(IconManager.Group.Folders) && FolderDefaultCheck.IsChecked == true;
            bool changeDefault = applyDefault ? icons.FolderDefault != palette : hadFolderDefault;
            if (!pointers && windows == 0 && include.Count == 0 && !changeDefault)
            {
                ConfirmSummary.Text = applyDefault
                    ? "У обычных папок уже выбран этот цвет. Измените цвет или снимите галочку для восстановления."
                    : "Выберите хотя бы один объект или вернитесь к набору.";
                return;
            }
            Dismiss(sender, e);
            bool success = await Perform("Применяю…", () =>
            {
                if (changeDefault) icons.SetFolderDefault(applyDefault ? palette : null);
                void ApplyIcons() { if (include.Count > 0) count = icons.ApplySelected(palette, include); }
                try
                {
                    if (pointers) manager.Apply(palette, size, CursorFiles.Pack(palette), ApplyIcons);
                    else ApplyIcons();
                }
                catch (Exception ex) when (changeDefault)
                {
                    throw new InvalidOperationException(ex.Message + (applyDefault
                        ? "\nЗначок папок для всего ПК уже изменён. Его можно отменить кнопкой «Вернуть прежние»."
                        : "\nПрежний значок папок для всего ПК уже восстановлен."), ex);
                }
                try
                {
                    if (!theme) companion.SetIcons(palette, surfaces);
                    else if (windows != 0) companion.Enable(palette, windows);
                    else if (companion.Active != null) companion.Disable();
                }
                catch (Exception ex)
                {
                    throw new InvalidOperationException("Не удалось изменить декор. " + ex.Message +
                        (pointers || count > 0 || changeDefault ? "\nОстальные изменения применены. Их можно вернуть кнопкой «Вернуть прежние»." : ""), ex);
                }
            }, null);
            if (!success) return;
            surfaceChoice = (surfaceChoice & ~available) | surfaces;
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
                Notify(changeDefault ? "Значок папок изменён. Если виден старый, выйдите из Windows и войдите снова." :
                    "Применено · " + palette.Name + (count > 0 ? " · значков — " + count : "") +
                    (include.Count > count ? " · пропущено — " + (include.Count - count) : ""));
        }

        async void StopDecorations(object sender, RoutedEventArgs e)
        {
            Dismiss(sender, e);
            await Perform("Отключаю…", companion.Disable, "Помощник отключён.");
            if (section == Section.Themes && !inHub) { InitializeParts(); DrawParts(); }
        }
    }
}
