using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using Microsoft.Win32;
using Path = System.IO.Path;
using ShapePath = System.Windows.Shapes.Path;

namespace BowCursor
{
    public partial class MainWindow : Window
    {
        readonly SchemeManager manager;
        readonly IconManager icons;
        readonly CompanionStartup companion;
        int PointerCount => WithCursors ? Role.Gallery.Length : 0;
        int IconCount => WithIcons ? IconArt.Roles.Length : 0;
        int TotalCount => PointerCount + IconCount;
        readonly string preferences;
        readonly Action cleanup;
        readonly List<Cursor> cursors = new List<Cursor>();
        readonly DispatcherTimer toastTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(4) };
        DesktopState desktop;
        Palette selected;
        int baseSize, pendingSize, detail;
        bool dark = true, hotspots, busy, ready;
        IInputElement previousFocus;

        public MainWindow() : this(SchemeManager.Windows(), IconManager.Windows(), CompanionStartup.User(), Path.Combine(SchemeManager.UserFolder, "view.txt"), Cleanup.Run) { }

        internal MainWindow(SchemeManager manager, IconManager icons, CompanionStartup companion, string preferences, Action cleanup = null)
        {
            this.cleanup = cleanup;
            this.companion = companion;
            this.manager = manager;
            this.icons = icons;
            this.preferences = preferences;
            InitializeComponent();
            InitializeAppearance();
            ProfilePath.Text = @"%LOCALAPPDATA%\" + Path.GetFileName(SchemeManager.UserFolder);
            var available = SystemParameters.WorkArea;
            MinHeight = Math.Min(MinHeight, available.Height);
            MinWidth = Math.Min(MinWidth, available.Width);
            Width = Math.Min(Width, available.Width);
            Height = Math.Min(Height, available.Height);
            Workspace.SizeChanged += (_, __) => FitContent();
            Parts.SizeChanged += (_, __) =>
            {
                double cell = Parts.ActualHeight / Parts.Rows;
                Resources["PartDetail"] = cell < 100 ? Visibility.Collapsed : Visibility.Visible;
                Resources["PartIcon"] = Math.Max(16, Math.Min(36, Math.Floor(cell - 46)));
            };
            SizeChanged += (_, __) => FitNavigation(false);
            Icon = Logo.Source = Brand.Logo;
            BrandBar.Children.Add(Brand.Wordmark(Resources, 24));
            toastTimer.Tick += (_, __) => HideToast();
            Closing += (_, e) => e.Cancel = busy;
            desktop = GetDesktop();
            baseSize = desktop?.Size ?? 32;
            selected = desktop?.Active ?? Palette.All[0];
            ReadPreferences();
            LoadFavorites();
            ReadSelection();
            UpdateBackground();
            ShowScreen(true);
            Activated += (_, __) => { if (ready && !busy) UpdateStatus(); };
            Loaded += (_, __) => { ready = true; RefreshCursors(); };
        }

        Brush BrushFor(string key) => (Brush)FindResource(key);

        void FitContent()
        {
            double width = Workspace.ActualWidth, height = Workspace.ActualHeight;
            StatusBar.Height = height < 575 ? 60 : 69;
            Resources["CoverHeight"] = Math.Round(Math.Max(112, Math.Min(Math.Min(width * .208, height * .22), 198)));
            Resources["SampleHeight"] = Math.Round(Math.Max(94, Math.Min(126, height * .17)));
            GalleryHeader.Height = Math.Max(132, Math.Min(width * .205, height * .245));
            GalleryTip.Visibility = width < 690 ? Visibility.Collapsed : Visibility.Visible;
            MonitorBadge.Visibility = width < 730 ? Visibility.Collapsed : Visibility.Visible;
            Gallery.Columns = width < 730 ? 5 : 6;
        }

        void ReadPreferences()
        {
            if (preferences == null || !File.Exists(preferences)) return;
            try
            {
                string[] fields = File.ReadAllLines(preferences);
                if (fields.Length != 3 && fields.Length != 4) return;
                selected = Palette.All.FirstOrDefault(p => p.Key == fields[0] || p.Id == fields[0]) ?? selected;
                dark = fields[1] == "dark";
                hotspots = fields[2] == "show";
                if (fields.Length == 4 && int.TryParse(fields[3], out int size) && (size == 32 || size == 48 || size == 64))
                    baseSize = size;
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        void WindowClosed(object sender, EventArgs e)
        {
            FlushLook();
            updateGlass.Stop();
            GlassBorder.SetBackdrop(Frame, null, 0, 0);
            Sparks.Children.Clear();
            HideToast();
            ReleaseCursors();
        }

        // Save on change. Closing an idle window should never overwrite a newer
        // profile, or recreate preferences just removed by Cleanup.
        void SavePreferences()
        {
            if (preferences == null) return;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(preferences));
                string text = string.Join("\n", selected.Key, dark ? "dark" : "light", hotspots ? "show" : "hide", baseSize);
                LocalFiles.AtomicWrite(preferences, System.Text.Encoding.UTF8.GetBytes(text), true);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                Info("Не удалось сохранить настройки", "Цвет и размер могут сброситься при следующем запуске.\n" + ex.Message);
            }
        }

        void FillSwatches()
        {
            Swatches.Children.Clear();
            foreach (var color in selected.Owner.Variants)
            {
                var check = new ShapePath
                {
                    Data = (Geometry)FindResource("CheckIcon"),
                    Width = 14,
                    Height = 12,
                    Stroke = Brushes.White,
                    StrokeThickness = 2.3,
                    StrokeStartLineCap = PenLineCap.Round,
                    StrokeEndLineCap = PenLineCap.Round,
                    StrokeLineJoin = PenLineJoin.Round,
                    Stretch = Stretch.Uniform,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                };
                var disc = new Border { Width = 25, Height = 25, CornerRadius = new CornerRadius(14), Background = color.Main, Child = check };
                var ring = new Border { Width = 35, Height = 35, CornerRadius = new CornerRadius(20), BorderThickness = new Thickness(2), Child = disc };
                var button = new Button
                {
                    Tag = color,
                    Content = ring,
                    ToolTip = color.Name,
                    Style = (Style)FindResource("Base"),
                    Width = 39,
                    Height = 39,
                    Padding = new Thickness(0)
                };
                AutomationProperties.SetName(button, color.Name);
                button.Click += (_, __) =>
                {
                    if (selected == color) return;
                    selected = color;
                    UpdatePalette();
                    SavePreferences();
                };
                Swatches.Children.Add(button);
            }
        }

        void UpdatePalette()
        {
            PaletteName.Text = selected.Name;
            HeroHeart.Stroke = selected.Main;
            Banner.ImageSource = selected.Owner.Banner(selected);
            foreach (Button button in Swatches.Children)
            {
                bool active = button.Tag == selected;
                var ring = (Border)button.Content;
                ring.BorderBrush = active ? selected.Main : Brushes.Transparent;
                ring.Background = active ? BrushFor("Surface") : Brushes.Transparent;
                ((Border)ring.Child).Child.Visibility = active ? Visibility.Visible : Visibility.Hidden;
            }
            RebuildGallery();
            DisplayStatus();
        }

        void ChangeBackground(object sender, RoutedEventArgs e)
        {
            dark = sender == DarkMode;
            UpdateBackground();
            SavePreferences();
        }

        void UpdateBackground()
        {
            Resources["TileBg"] = dark ? BrushFor("Surface") : Ink.Color("#FAF9FB");
            Resources["TileLine"] = dark ? BrushFor("Hairline") : Ink.Color("#E2E0E5");
            Resources["TileText"] = dark ? Ink.Color("#E2DFE6") : Ink.Color("#3F3C45");
            Resources["TileHover"] = dark ? BrushFor("Hover") : Ink.Color("#FFE7E6");
            LightMode.Background = dark ? Brushes.Transparent : BrushFor("AccentWash");
            DarkMode.Background = dark ? BrushFor("AccentWash") : Brushes.Transparent;
            DarkMode.Foreground = BrushFor(dark ? "Accent" : "Muted");
            LightMode.Foreground = BrushFor(dark ? "Muted" : "Accent");
        }

        void DrawPointer(Grid box, Role role)
        {
            box.Children.Clear();
            box.Children.Add(new Image { Source = role.Draw(selected), Stretch = Stretch.Fill });
            if (!hotspots) return;
            double radius = box.Width > 100 ? 5 : 3.5;
            var dot = new Ellipse
            {
                Width = radius * 2,
                Height = radius * 2,
                Fill = Ink.Color("#0084FB"),
                Stroke = Brushes.White,
                StrokeThickness = 1.2
            };
            var layer = new Canvas { IsHitTestVisible = false };
            Canvas.SetLeft(dot, box.Width * role.Tip.X / 64 - radius);
            Canvas.SetTop(dot, box.Width * role.Tip.Y / 64 - radius);
            layer.Children.Add(dot);
            box.Children.Add(layer);
        }

        void RebuildGallery()
        {
            ReleaseCursors();
            Gallery.Children.Clear();
            if (section == Section.Themes)
            {
                DrawParts();
                return;
            }
            GalleryTitle.Text = Caption(section);
            GalleryCount.Text = TotalCount.ToString();
            GalleryTip.Text = WithIcons ? "Нажмите на иконку, чтобы увеличить" : "Наведите на курсор, чтобы примерить";
            if (WithIcons)
            {
                foreach (var key in IconArt.Roles)
                {
                    var content = new StackPanel();
                    content.Children.Add(new Image { Width = 54, Height = 54, Source = IconArt.Preview(key, selected, 54) });
                    content.Children.Add(new TextBlock { Text = IconArt.Label(key), HorizontalAlignment = HorizontalAlignment.Center,
                        Margin = new Thickness(0, 3, 0, 0) });
                    var tile = new Button { Style = (Style)FindResource("Tile"), Tag = key, Content = content };
                    AutomationProperties.SetName(tile, IconArt.Label(key));
                    tile.Click += (_, __) => OpenDetail(Array.IndexOf(IconArt.Roles, key));
                    HoverMotion(tile);
                    Gallery.Children.Add(tile);
                }
            }
            if (WithCursors) foreach (var role in Role.Gallery)
            {
                var box = new Grid { Width = 49, Height = 49 };
                DrawPointer(box, role);
                var content = new StackPanel();
                content.Children.Add(box);
                content.Children.Add(new TextBlock { Text = role.Caption, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 5, 0, 0) });
                var button = new Button { Style = (Style)FindResource("Tile"), Tag = role, Content = content };
                AutomationProperties.SetName(button, role.Description);
                button.Click += (_, __) => OpenDetail(IconCount + Array.IndexOf(Role.Gallery, role));
                HoverMotion(button);
                Gallery.Children.Add(button);
            }
            var stack = new StackPanel();
            stack.Children.Add(new ShapePath
            {
                Style = (Style)FindResource("Glyph"),
                Data = (Geometry)FindResource("ExportIcon"),
                Width = 29,
                Height = 29,
                StrokeThickness = 2,
                Margin = new Thickness(0, 6, 0, 11),
                HorizontalAlignment = HorizontalAlignment.Center
            });
            stack.Children.Add(new TextBlock { Text = "Сохранить ZIP" });
            var export = new Button
            {
                Style = (Style)FindResource("Tile"),
                Content = stack,
                Background = BrushFor("AccentWash"),
                Foreground = BrushFor("Accent"),
                BorderBrush = BrushFor("Rim"),
                ToolTip = "Сохранить набор в ZIP-архив"
            };
            AutomationProperties.SetName(export, "Сохранить ZIP");
            export.Click += ExportClick;
            HoverMotion(export);
            Gallery.Children.Add(export);
            if (ready) RefreshCursors();
        }

        void ReleaseCursors()
        {
            Trial.Cursor = null;
            foreach (Button tile in Gallery.Children) tile.ClearValue(CursorProperty);
            foreach (var cursor in cursors) cursor.Dispose();
            cursors.Clear();
        }

        protected override void OnDpiChanged(DpiScale oldDpi, DpiScale newDpi)
        {
            base.OnDpiChanged(oldDpi, newDpi);
            if (ready) Dispatcher.BeginInvoke(new Action(RefreshCursors));
        }

        void RefreshCursors()
        {
            ReleaseCursors();
            if (section != Section.Cursors || inHub) return;
            int pixels = Math.Min(256, (int)Math.Round(baseSize * VisualTreeHelper.GetDpi(this).DpiScaleX));
            try
            {
                for (int i = 0; i < Role.Gallery.Length; i++)
                {
                    var cursor = CursorFiles.Preview(Role.Gallery[i], selected, pixels);
                    cursors.Add(cursor);
                    ((Button)Gallery.Children[IconCount + i]).Cursor = cursor;
                }
                if (detail >= IconCount && detail < TotalCount) Trial.Cursor = cursors[detail - IconCount];
            }
            catch (System.ComponentModel.Win32Exception)
            {
                ReleaseCursors();
                Notify("Не удалось загрузить курсор для примерки.");
            }
        }

        DesktopState GetDesktop()
        {
            try { return manager.ReadState(); }
            catch (Exception e)
            {
                Info("Не удалось прочитать настройки Windows", e.Message);
                return null;
            }
        }

        void UpdateStatus()
        {
            desktop = GetDesktop();
            DisplayStatus();
        }

        void DisplayStatus()
        {
            if (WithIcons) { DisplayIconStatus(); return; }
            bool installed = desktop?.Active != null;
            bool saved = desktop?.CanRestore == true;
            bool matches = desktop?.Active == selected && desktop.Size == baseSize && desktop.SavedForLogin;
            string current = desktop?.Scheme ?? "Нет доступа";
            if (current == "Windows Default" || current == "Windows Aero") current = "Стандартные курсоры";
            if (installed) current = desktop.Active.Label;
            if (desktop != null) current += "  ·  " + desktop.Size + " px";
            CurrentTheme.Text = current;
            CurrentTheme.ToolTip = desktop?.Scheme;
            RestoreButton.IsEnabled = saved;
            RestoreButton.ToolTip = saved ? "Восстановить указатели, которые были до установки первого набора" : "Станет доступно после первого применения темы";
            ApplyButton.IsEnabled = desktop != null && !matches;
            ApplyLabel.Text = matches ? "Набор применён" : "Применить курсоры";
            ApplyButton.ToolTip = matches ? "Эта расцветка уже установлена" : "Установить 17 курсоров · " + baseSize + " px";
        }

        void ShowPanel(StackPanel panel, string title)
        {
            HideToast();
            previousFocus = Keyboard.FocusedElement;
            foreach (var item in new[] { HelpPanel, SettingsPanel, DetailPanel, InfoPanel, UpdatesPanel, ConfirmPanel, CleanupPanel })
                item.Visibility = item == panel ? Visibility.Visible : Visibility.Collapsed;
            DialogTitle.Text = title;
            MainContent.IsEnabled = false;
            Overlay.Visibility = Visibility.Visible;
            Reveal(Dialog, 0, 10, 260);
            DialogClose.Focus();
        }

        void Dismiss(object sender, RoutedEventArgs e)
        {
            Overlay.Visibility = Visibility.Collapsed;
            MainContent.IsEnabled = true;
            if (previousFocus != null) Keyboard.Focus(previousFocus);
        }

        void OverlayClick(object sender, MouseButtonEventArgs e)
        {
            if (e.OriginalSource == Overlay) Dismiss(sender, e);
        }

        void Info(string title, string message)
        {
            InfoText.Text = message;
            ShowPanel(InfoPanel, title);
        }

        void OpenHelp(object sender, RoutedEventArgs e) => ShowPanel(HelpPanel, "Как пользоваться");

        void OpenSettings(object sender, RoutedEventArgs e)
        {
            CleanupButton.IsEnabled = cleanup != null;
            pendingSize = baseSize;
            DisableTrim.Visibility = companion.Active == null ? Visibility.Collapsed : Visibility.Visible;
            ShowHotspot.IsChecked = hotspots;
            Sizes.Children.Clear();
            foreach (int size in new[] { 32, 48, 64, baseSize, desktop?.Size ?? baseSize }.Distinct().OrderBy(x => x))
            {
                double side = Math.Min(52, size * .79);
                var content = new StackPanel();
                var icon = new Image { Width = side, Height = side, Source = Role.All[0].Draw(selected), VerticalAlignment = VerticalAlignment.Center };
                content.Children.Add(new Border { Height = 53, Child = icon });
                content.Children.Add(new TextBlock { Text = size + " px", Margin = new Thickness(0, 5, 0, 0), HorizontalAlignment = HorizontalAlignment.Center });
                var button = new Button
                {
                    Style = (Style)FindResource("Secondary"),
                    Tag = size,
                    Content = content,
                    Height = 104,
                    Margin = new Thickness(4, 0, 4, 0),
                    Padding = new Thickness(0)
                };
                AutomationProperties.SetName(button, size + " пикселей");
                button.Click += (_, __) => { pendingSize = size; UpdateSizeButtons(); };
                Sizes.Children.Add(button);
            }
            UpdateSizeButtons();
            ShowPanel(SettingsPanel, "Настройки");
        }

        void UpdateSizeButtons()
        {
            foreach (Button button in Sizes.Children)
            {
                bool active = (int)button.Tag == pendingSize;
                button.BorderBrush = BrushFor(active ? "Accent" : "Hairline");
                button.Background = BrushFor(active ? "AccentWash" : "Raised");
                button.BorderThickness = new Thickness(active ? 2 : 1);
            }
        }

        void SaveSettings(object sender, RoutedEventArgs e)
        {
            bool sizeChanged = pendingSize != baseSize;
            baseSize = pendingSize;
            bool previewChanged = hotspots != (ShowHotspot.IsChecked == true);
            hotspots = ShowHotspot.IsChecked == true;
            if (!inHub && section == Section.Cursors && (previewChanged || sizeChanged)) RebuildGallery();
            DisplayStatus();
            Dismiss(sender, e);
            SavePreferences();
            if (sizeChanged && !Overlay.IsVisible) Notify("Выбран размер " + baseSize + " px. Примените набор, чтобы изменить курсоры в Windows.");
        }

        async void RefreshShell(object sender, RoutedEventArgs e)
        {
            Dismiss(sender, e);
            if (await Perform("Обновляю…", icons.RefreshIcons, null))
                Info("Windows получила запрос на обновление", "Откройте «Пуск» и Проводник заново. Если старые значки остались, сохраните работу и выйдите из учётной записи Windows, затем войдите снова.");
        }

        void OpenCleanup(object sender, RoutedEventArgs e)
        {
            ShowPanel(CleanupPanel, "Очистить данные KittyApp?");
            CancelCleanup.Focus();
        }

        async void ClearData(object sender, RoutedEventArgs e)
        {
            if (busy || cleanup == null || !CleanupPanel.IsVisible) return;
            Dismiss(sender, e);
            if (!await Perform("Очищаю…", cleanup, null)) return;

            RestoreLook(false);
            favorites.Clear();
            skippedIcons.Clear();
            Locations.Children.Clear();
            savedParts = updateMessage = null;
            surfaceChoice = Decorations.None;
            themeColor = null;
            Array.Clear(picked, 0, picked.Length);
            selected = Palette.All[0];
            baseSize = pendingSize = desktop?.Size ?? 32;
            savedOnly = hotspots = false;
            dark = true;
            listing = Section.Catalog;
            Search.Clear();
            PackScroll.ScrollToTop();
            UpdateBackground();
            ShowScreen(true);
            Notify("Данные KittyApp очищены. Прежнее оформление восстановлено.");
        }

        void OpenDetail(int index)
        {
            ShowPanel(DetailPanel, "");
            DisplayRole(index);
        }

        void DisplayRole(int index)
        {
            int length = TotalCount;
            detail = (index + length) % length;
            if (detail < IconCount)
            {
                string key = IconArt.Roles[detail];
                DialogTitle.Text = IconArt.Label(key);
                DetailTip.Text = key == "windows" ? "Значок для ярлыка центра обновления Windows." :
                    "Иконка · " + selected.Name + " · от 16 до 256 пикселей";
                LargeIcon.Children.Clear();
                LargeIcon.Children.Add(new Image { Source = IconArt.Preview(key, selected, 157) });
                Trial.Cursor = Cursors.Arrow;
            }
            else
            {
                int i = detail - IconCount;
                var role = Role.Gallery[i];
                DialogTitle.Text = role.Description;
                DetailTip.Text = "Наведите мышь на поле для примерки.";
                DrawPointer(LargeIcon, role);
                Trial.Cursor = cursors.Count == PointerCount ? cursors[i] : Cursors.Arrow;
            }
            Reveal(LargeIcon, 0, 6, 240);
            DetailCount.Text = (detail + 1) + " из " + length;
        }

        void PreviousRole(object sender, RoutedEventArgs e) => DisplayRole(detail - 1);
        void NextRole(object sender, RoutedEventArgs e) => DisplayRole(detail + 1);

        void KeyPressed(object sender, KeyEventArgs e)
        {
            if (busy) return;
            if (StudioKeys(e)) { e.Handled = true; return; }
            if (StudioLayer.IsVisible) return;
            if (Overlay.IsVisible)
            {
                if (e.Key == Key.Escape) { Dismiss(sender, e); e.Handled = true; }
                else if (DetailPanel.IsVisible && (e.Key == Key.Left || e.Key == Key.Right))
                {
                    DisplayRole(detail + (e.Key == Key.Left ? -1 : 1));
                    e.Handled = true;
                }
            }
            else if (inHub && e.Key == Key.F && Keyboard.Modifiers == ModifierKeys.Control)
            {
                Search.Focus();
                Search.SelectAll();
                e.Handled = true;
            }
            else if (inHub && e.Key == Key.Escape && Search.Text.Length > 0) { ResetSearch(sender, e); e.Handled = true; }
            else if (!inHub && e.Key == Key.Escape) { ShowScreen(true); e.Handled = true; }
            else if (e.Key == Key.F1) { OpenHelp(sender, e); e.Handled = true; }
        }

        void Notify(string message)
        {
            HideToast();
            ToastText.Text = message;
            Toast.Visibility = Visibility.Visible;
            Reveal(Toast, 0, 10, 220);
            toastTimer.Start();
        }

        void HideToast()
        {
            toastTimer.Stop();
            Toast.Visibility = Visibility.Collapsed;
        }

        // WPF's renderer needs a dedicated STA for background export.
        static Task RunSta(Action work)
        {
            var task = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            var thread = new Thread(() =>
            {
                try { work(); task.SetResult(true); }
                catch (Exception e) { task.SetException(e); }
                finally { Dispatcher.CurrentDispatcher.InvokeShutdown(); }
            });
            thread.SetApartmentState(ApartmentState.STA);
            thread.IsBackground = true;
            thread.Start();
            return task.Task;
        }

        async Task<bool> Perform(string progress, Action work, string success)
        {
            if (busy) return false;
            busy = true;
            HideToast();
            ApplyLabel.Text = progress;
            Frame.IsEnabled = false;
            try
            {
                await RunSta(work);
                if (success != null) Notify(success);
                return true;
            }
            catch (Exception e) { Info("Не удалось завершить действие", e.Message); return false; }
            finally
            {
                Frame.IsEnabled = true;
                busy = false;
                UpdateStatus();
            }
        }

        async void ApplyClick(object sender, RoutedEventArgs e)
        {
            var color = selected;
            int size = baseSize;
            if (WithIcons) { await ConfirmIcons(); return; }
            if (await Perform("Применяю…", () => manager.Apply(color, size, CursorFiles.Pack(color)),
                "Набор «" + color.Label + "» установлен. Приложение можно закрыть.")) SavePreferences();
        }

        async void RestoreClick(object sender, RoutedEventArgs e)
        {
            if (WithIcons)
            {
                if (await Perform("Возвращаю…", () =>
                {
                    if (icons.HasFolderDefault) icons.SetFolderDefault(null);
                    if (icons.CanRestore) icons.Restore();
                    else icons.RefreshIcons();
                    if (WithCursors) companion.Disable();
                    else companion.SetIcons(null, Decorations.None);
                    if (WithCursors && manager.ReadState().CanRestore) manager.Restore();
                }, WithCursors ? "Прежние иконки и курсоры восстановлены." : "Прежние иконки восстановлены."))
                {
                    skippedIcons.Clear();
                    surfaceChoice = Decorations.None;
                    if (WithCursors) { savedParts = null; themeColor = null; }
                    SaveSelection();
                    if (WithCursors && !inHub) { InitializeParts(); DrawParts(); }
                }
                return;
            }
            await Perform("Возвращаю…", manager.Restore, "Прежние курсоры и настройки Windows восстановлены.");
        }

        async void ExportClick(object sender, RoutedEventArgs e)
        {
            var color = selected;
            var dialog = new SaveFileDialog
            {
                Title = "Сохранить набор " + color.Owner.Title,
                Filter = "ZIP-архив|*.zip",
                DefaultExt = ".zip",
                FileName = Caption(section) + " - " + color.Owner.Title + " - " + color.Name + ".zip",
                OverwritePrompt = true
            };
            if (dialog.ShowDialog(this) != true) return;
            string target = dialog.FileName;
            await Perform("Сохраняю…", () =>
            {
                using (var data = new MemoryStream())
                {
                    using (var zip = new ZipArchive(data, ZipArchiveMode.Create, true))
                    {
                        if (WithCursors) CursorFiles.WritePack(zip, color.Folder, CursorFiles.Pack(color));
                        if (WithIcons) foreach (var item in IconArt.Pack(color))
                        {
                            using (var destination = zip.CreateEntry("Icons/" + item.Key + ".ico").Open())
                                destination.Write(item.Value, 0, item.Value.Length);
                        }
                    }
                    LocalFiles.AtomicWrite(target, data.ToArray(), true);
                }
            }, "Готово! Набор сохранён в ZIP.");
        }

        void MinimizeWindow(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
        void ToggleMaximized(object sender, RoutedEventArgs e) => WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
        void CloseWindow(object sender, RoutedEventArgs e) => Close();
    }
}
