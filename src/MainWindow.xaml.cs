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
    // Apply breakpoints before measuring children. A SizeChanged handler runs
    // after arrange and would require another pass using the new sidebar width.
    internal sealed class AdaptiveGrid : Grid
    {
        internal Action<Size> Fit;
        Size last = Size.Empty;

        protected override Size MeasureOverride(Size available)
        {
            if (available != last && available.Width > 0 && available.Height > 0 &&
                !double.IsInfinity(available.Width) && !double.IsInfinity(available.Height))
            {
                last = available;
                Fit?.Invoke(available);
            }
            return base.MeasureOverride(available);
        }
    }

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
        readonly List<Image> tileImages = new List<Image>();
        GalleryArt galleryArt, previousArt;
        readonly DispatcherTimer toastTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(4) };
        DesktopState desktop;
        bool currentArrow;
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
            Frame.Fit = size => FitNavigation(false, size.Width, size.Height);
            Workspace.Fit = FitContent;
            Parts.SizeChanged += (_, __) =>
            {
                double cell = Parts.ActualHeight / Parts.Rows;
                SetMetric(Parts, "PartDetail", cell < 100 ? Visibility.Collapsed : Visibility.Visible);
                SetMetric(Parts, "PartIcon", Math.Max(16, Math.Min(36, Math.Floor(cell - 46))));
            };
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

        static void SetMetric(FrameworkElement scope, string key, object value)
        {
            if (!Equals(scope.Resources[key], value)) scope.Resources[key] = value;
        }

        void FitContent(Size size)
        {
            double width = size.Width, height = size.Height;
            StatusBar.Height = height < 575 ? 60 : 69;
            FitPacks(width);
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
            ready = false;
            FinishPreviewSave();
            FlushLook();
            updateGlass.Stop();
            GlassBorder.SetBackdrop(Frame, null, 0, 0);
            Sparks.Children.Clear();
            HideToast();
            ReleaseCursors();
        }

        string ViewSettings() => string.Join("\n", selected.Key, dark ? "dark" : "light", hotspots ? "show" : "hide", baseSize);

        Exception WritePreferences(string text)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(preferences));
                LocalFiles.AtomicWrite(preferences, System.Text.Encoding.UTF8.GetBytes(text), true);
                return null;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException ||
                ex is System.Security.SecurityException) { return ex; }
        }

        // Browsing colors must not wait on a disk flush. Take immutable
        // snapshots on the UI thread, serialize writes on the pool, and
        // skip intermediate choices that haven't begun writing yet.
        int previewRevision;
        Task<Exception> previewSave = Task.FromResult<Exception>(null);

        async void SavePreview()
        {
            if (preferences == null) return;
            string text = ViewSettings();
            int revision = Interlocked.Increment(ref previewRevision);
            previewSave = previewSave.ContinueWith(_ => Volatile.Read(ref previewRevision) == revision
                ? WritePreferences(text) : null, TaskScheduler.Default);
            var error = await previewSave;
            if (error != null && revision == previewRevision && IsVisible)
                Notify(Strings.SaveSettingsFailed + " " + error.Message);
        }

        // Only wait on independent file work. Never start a new write on
        // close, or leave one behind after a reset or an explicit apply.
        void FinishPreviewSave()
        {
            previewSave.GetAwaiter().GetResult();
            Interlocked.Increment(ref previewRevision);
        }

        bool SavePreferences()
        {
            if (preferences == null) return true;
            FinishPreviewSave();
            var error = WritePreferences(ViewSettings());
            if (error == null) return true;
            Info(Strings.SaveSettingsFailed, Strings.SaveSettingsHint + error.Message);
            return false;
        }

        void FillSwatches()
        {
            Swatches.Children.Clear();
            if (selected.Owner.Variants.Length == 1)
            {
                Swatches.Children.Add(new Ellipse { Width = 17, Height = 17, Fill = selected.Main, Margin = new Thickness(5, 6, 0, 6) });
                return;
            }
            foreach (var color in selected.Owner.Variants)
            {
                var check = new ShapePath
                {
                    Data = (Geometry)FindResource("CheckIcon"),
                    Width = 14,
                    Height = 12,
                    Stroke = ContrastInk((SolidColorBrush)color.Main),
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
                    UpdatePalette(true);
                    SavePreview();
                };
                Swatches.Children.Add(button);
            }
        }

        static Brush ContrastInk(SolidColorBrush brush)
        {
            var c = brush.Color;
            return .299 * c.R + .587 * c.G + .114 * c.B > 165 ? Brushes.Black : Brushes.White;
        }

        void UpdatePalette(bool recolor = false)
        {
            PaletteName.Text = selected.Name;
            HeroHeart.Stroke = selected.Main;
            Banner.ImageSource = selected.Cover;
            foreach (var button in Swatches.Children.OfType<Button>())
            {
                bool active = button.Tag == selected;
                var ring = (Border)button.Content;
                ring.BorderBrush = active ? selected.Main : Brushes.Transparent;
                ring.Background = active ? BrushFor("Surface") : Brushes.Transparent;
                ((Border)ring.Child).Child.Visibility = active ? Visibility.Visible : Visibility.Hidden;
            }
            if (recolor && galleryArt != null && tileImages.Count == TotalCount)
            {
                var next = previousArt?.Color == selected ? previousArt : new GalleryArt(selected, WithIcons);
                previousArt = galleryArt;
                galleryArt = next;
                for (int i = 0; i < tileImages.Count; i++) tileImages[i].Source = next.Images[i];
                if (ready && WithCursors) RefreshCursors();
            }
            else RebuildGallery();
            DisplayStatus();
        }

        void ChangeBackground(object sender, RoutedEventArgs e)
        {
            dark = sender == DarkMode;
            UpdateBackground();
            SavePreview();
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

        Image DrawPointer(Grid box, Role role, DrawingImage drawing = null)
        {
            box.Children.Clear();
            var image = new Image { Source = drawing ?? role.Draw(selected), Stretch = Stretch.Fill };
            box.Children.Add(image);
            if (!hotspots) return image;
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
            return image;
        }

        void RebuildGallery()
        {
            ReleaseCursors();
            galleryArt = previousArt = null;
            tileImages.Clear();
            Gallery.Children.Clear();
            if (section == Section.Themes)
            {
                DrawParts();
                return;
            }
            GalleryTitle.Text = Caption(section);
            galleryArt = new GalleryArt(selected, WithIcons);
            GalleryCount.Text = TotalCount.ToString();
            GalleryTip.Text = WithIcons ? Strings.EnlargeIcon : Strings.TryCursor;
            if (WithIcons)
            {
                foreach (var key in IconArt.Roles)
                {
                    var content = new StackPanel();
                    var image = new Image { Width = 54, Height = 54, Source = galleryArt.Images[tileImages.Count] };
                    tileImages.Add(image);
                    content.Children.Add(image);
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
                tileImages.Add(DrawPointer(box, role, galleryArt.Images[tileImages.Count]));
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
            stack.Children.Add(new TextBlock { Text = Strings.SaveZip });
            var export = new Button
            {
                Style = (Style)FindResource("Tile"),
                Content = stack,
                Background = BrushFor("AccentWash"),
                Foreground = BrushFor("Accent"),
                BorderBrush = BrushFor("Rim"),
                ToolTip = Strings.ExportHint
            };
            AutomationProperties.SetName(export, Strings.SaveZip);
            export.Click += ExportClick;
            HoverMotion(export);
            Gallery.Children.Add(export);
            if (ready) RefreshCursors();
        }

        void ReleaseCursors()
        {
            Trial.Cursor = null;
            if (cursors.Count == 0) return;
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
            if (!ready || section != Section.Cursors || inHub || galleryArt == null) return;
            int pixels = Math.Min(256, (int)Math.Round(baseSize * VisualTreeHelper.GetDpi(this).DpiScaleX));
            try
            {
                for (int i = 0; i < Role.Gallery.Length; i++)
                {
                    var cursor = galleryArt.Pointer(i, pixels);
                    cursors.Add(cursor);
                    ((Button)Gallery.Children[IconCount + i]).Cursor = cursor;
                }
                if (detail >= IconCount && detail < TotalCount) Trial.Cursor = cursors[detail - IconCount];
            }
            catch (System.ComponentModel.Win32Exception)
            {
                ReleaseCursors();
                Notify(Strings.PreviewCursorFailed);
            }
        }

        DesktopState GetDesktop()
        {
            try
            {
                var state = manager.ReadState();
                currentArrow = state.Active != null && manager.HasCurrentArrow(state.Active);
                return state;
            }
            catch (Exception e)
            {
                Info(Strings.ReadWindowsFailed, e.Message);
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
            bool matches = desktop?.Active == selected && desktop.Size == baseSize && desktop.SavedForLogin && currentArrow;
            string current = desktop?.Scheme ?? Strings.NoAccess;
            if (current == "Windows Default" || current == "Windows Aero") current = Strings.DefaultCursors;
            if (installed) current = desktop.Active.Label;
            if (desktop != null) current += "  ·  " + desktop.Size + " px";
            CurrentTheme.Text = current;
            CurrentTheme.ToolTip = desktop?.Scheme;
            RestoreButton.IsEnabled = saved;
            RestoreButton.ToolTip = saved ? Strings.RestoreCursorsHint : Strings.RestoreHint;
            ApplyButton.IsEnabled = desktop != null && !matches;
            ApplyLabel.Text = matches ? Strings.PackApplied : Strings.ApplyCursors;
            ApplyButton.ToolTip = matches ? Strings.ColorInstalled : Strings.InstallCursors + baseSize + " px";
        }

        void ShowPanel(StackPanel panel, string title)
        {
            HideToast();
            previousFocus = Keyboard.FocusedElement;
            foreach (var item in new[] { HelpPanel, SettingsPanel, TaskbarPanel, DetailPanel, InfoPanel, UpdatesPanel, ConfirmPanel, CleanupPanel })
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

        void OpenHelp(object sender, RoutedEventArgs e) => ShowPanel(HelpPanel, Strings.HowTo);

        void OpenSettings(object sender, RoutedEventArgs e)
        {
            SettingsVersion.Text = "KittyApp " + Releases.Display(UpdateStore.Current);
            SelectLanguage();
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
                AutomationProperties.SetName(button, size + Strings.Pixels);
                button.Click += (_, __) => { pendingSize = size; UpdateSizeButtons(); };
                Sizes.Children.Add(button);
            }
            UpdateSizeButtons();
            ShowPanel(SettingsPanel, Strings.Settings);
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
            if (sizeChanged && !Overlay.IsVisible) Notify(Strings.SizeSelected + baseSize + Strings.ApplySize);
        }

        async void RefreshShell(object sender, RoutedEventArgs e)
        {
            Dismiss(sender, e);
            if (await Perform(Strings.Refreshing, icons.RefreshIcons, null))
                Info(Strings.RefreshRequested, Strings.RefreshHelp);
        }

        void OpenCleanup(object sender, RoutedEventArgs e)
        {
            ShowPanel(CleanupPanel, Strings.ClearConfirm);
            CancelCleanup.Focus();
        }

        async void ClearData(object sender, RoutedEventArgs e)
        {
            if (busy || cleanup == null || !CleanupPanel.IsVisible) return;
            Dismiss(sender, e);
            FinishPreviewSave();
            FlushLook();
            if (!await Perform(Strings.Clearing, cleanup, null)) return;

            RestoreLook(false);
            AppLanguage.Set(LanguageChoice.Windows);
            RefreshLanguage();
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
            Notify(Strings.DataCleared);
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
                DetailTip.Text = key == "windows" ? Strings.WindowsIconHint :
                    Strings.IconPrefix + selected.Name + Strings.IconSizes;
                LargeIcon.Children.Clear();
                LargeIcon.Children.Add(new Image { Source = IconArt.Preview(key, selected, 157) });
                Trial.Cursor = Cursors.Arrow;
            }
            else
            {
                int i = detail - IconCount;
                var role = Role.Gallery[i];
                DialogTitle.Text = role.Description;
                DetailTip.Text = Strings.TryArea;
                DrawPointer(LargeIcon, role, galleryArt?.Images[i]);
                Trial.Cursor = cursors.Count == PointerCount ? cursors[i] : Cursors.Arrow;
            }
            Reveal(LargeIcon, 0, 6, 240);
            DetailCount.Text = (detail + 1) + Strings.Of + length;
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
            catch (Exception e) { Info(Strings.ActionFailed, e.Message); return false; }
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
            if (await Perform(Strings.Applying, () => manager.Apply(color, size, CursorFiles.Pack(color)),
                Strings.PackPrefix + color.Label + Strings.PackInstalled)) SavePreferences();
        }

        async void RestoreClick(object sender, RoutedEventArgs e)
        {
            if (WithIcons)
            {
                if (await Perform(Strings.Restoring, () =>
                {
                    if (icons.HasFolderDefault) icons.SetFolderDefault(null);
                    if (icons.CanRestore) icons.Restore();
                    else icons.RefreshIcons();
                    if (WithCursors) companion.Disable();
                    else companion.SetIcons(null, Decorations.None);
                    if (WithCursors && manager.ReadState().CanRestore) manager.Restore();
                }, WithCursors ? Strings.AllRestored : Strings.IconsRestored))
                {
                    skippedIcons.Clear();
                    surfaceChoice = Decorations.None;
                    if (WithCursors) { savedParts = null; themeColor = null; }
                    SaveSelection();
                    if (WithCursors && !inHub) { InitializeParts(); DrawParts(); }
                }
                return;
            }
            await Perform(Strings.Restoring, manager.Restore, Strings.CursorsRestored);
        }

        async void ExportClick(object sender, RoutedEventArgs e)
        {
            var color = selected;
            var dialog = new SaveFileDialog
            {
                Title = Strings.SavePack + color.Owner.Title,
                Filter = Strings.ZipFilter,
                DefaultExt = ".zip",
                FileName = Caption(section) + " - " + color.Owner.Title + " - " + color.Name + ".zip",
                OverwritePrompt = true
            };
            if (dialog.ShowDialog(this) != true) return;
            string target = dialog.FileName;
            await Perform(Strings.Saving, () =>
            {
                using (var data = new MemoryStream())
                {
                    using (var zip = new ZipArchive(data, ZipArchiveMode.Create, true))
                    {
                        if (WithCursors) CursorFiles.WritePack(zip, color.Folder, CursorFiles.Pack(color));
                        if (WithIcons) IconArt.WritePack(zip, "Icons/", IconArt.Pack(color));
                    }
                    LocalFiles.AtomicWrite(target, data.ToArray(), true);
                }
            }, Strings.ZipSaved);
        }

        void MinimizeWindow(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
        void ToggleMaximized(object sender, RoutedEventArgs e) => WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
        void CloseWindow(object sender, RoutedEventArgs e) => Close();
    }
}
