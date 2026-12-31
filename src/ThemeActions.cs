using System;
using System.Collections.Generic;
using System.Linq;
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
            ("hub", "Панель задач", "Кружево и сердца", Decorations.Taskbar)
        };
        readonly bool[] picked = new bool[choices.Length];
        Decorations WindowOptions => choices.Where((c,i) => picked[i]).Aggregate(Decorations.None, (all, c) => all | c.option);
        IconManager.Group Groups => section == Section.Icons ? IconManager.Group.All :
            (picked[1] ? IconManager.Group.Desktop : 0) | (picked[2] ? IconManager.Group.Folders : 0) |
            (picked[3] ? IconManager.Group.Shortcuts : 0);

        void InitializeParts()
        {
            var options = companion.Options;
            for (int i = 0; i < choices.Length; i++)
                picked[i] = choices[i].option == 0 ? options == 0 : options.HasFlag(choices[i].option);
        }

        void SelectAllParts(object sender, RoutedEventArgs e) => ChooseAll(true);
        void ClearParts(object sender, RoutedEventArgs e) => ChooseAll(false);
        void ChooseAll(bool value)
        {
            for (int i = 0; i < picked.Length; i++) picked[i] = value;
            DrawParts();
        }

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
            TrimSample.Source = TaskbarTrim.Preview(selected, 934, 60, 300);
            BarApps.Children.Clear();
            foreach (var role in new[] { "windows", "explorer", "chrome", "vscode", "store", "settings" })
                BarApps.Children.Add(new Image { Source = IconArt.Preview(role, selected, 34),
                    Width = 33, Height = 33, Margin = new Thickness(8,7,8,0) });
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
                        Tag = text, FontSize = 13, IsChecked = true, Margin = new Thickness(0,4,0,4) };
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
            await Perform("Применяю…", () =>
            {
                var pack = include.Count > 0 ? IconArt.Pack(palette) : null;
                void ApplyIcons() { if (pack != null) count = icons.Apply(palette, pack, include); }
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
            if (!Overlay.IsVisible)
                Notify("Применено · " + palette.Name + (count > 0 ? " · обновлено значков — " + count : ""));
        }

        async void StopDecorations(object sender, RoutedEventArgs e)
        {
            Dismiss(sender, e);
            await Perform("Отключаю…", companion.Disable, "Декор окон и панели задач отключён.");
            if (section == Section.Themes && !inHub) { InitializeParts(); DrawParts(); }
        }
    }
}
