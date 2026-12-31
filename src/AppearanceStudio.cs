using System;
using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace BowCursor
{
    public partial class AppearancePane : UserControl
    {
        public AppearancePane() => InitializeComponent();
    }

    public partial class MainWindow
    {
        bool syncingStudio, returnToSettings, studioClosing;
        IInputElement studioReturn;
        static readonly string[] AccentColors = { null, "#FF8799", "#FFB586", "#8FE0C1", "#83C5FF", "#B6A1FF", "#FAFAFF" };

        void InitializeAppearance()
        {
            look = AppearanceOptions.Read(AppearanceFolder);
            bool unreadable = false;
            if (File.Exists(PicturePath))
            {
                try { picture = AppearanceOptions.Decode(AppearanceOptions.ReadPicture(PicturePath)); }
                catch (Exception) { unreadable = true; }
            }
            saveLook.Tick += (_, __) => FlushLook();
            updateGlass.Tick += (_, __) => RefreshGlass();
            BuildSwatches();
            ApplyLook();
            InitializeMotion();
            if (unreadable) Loaded += (_, __) => Notify("Не удалось открыть сохранённый фон. Выберите изображение заново.");

            Studio.StyleTab.Click += (_, __) => StudioPage(0);
            Studio.BackgroundTab.Click += (_, __) => StudioPage(1);
            Studio.EffectsTab.Click += (_, __) => StudioPage(2);
            Studio.ClosePane.Click += (_, __) => CloseStudio();
            Studio.Done.Click += (_, __) => CloseStudio();
            Studio.ResetLook.Click += (_, __) => PictureAction(() =>
            {
                if (File.Exists(PicturePath)) File.Delete(PicturePath);
                RestoreLook(true);
                Notify("Исходное оформление восстановлено.");
            });
            Studio.GlassMode.Click += MaterialChanged;
            Studio.SolidMode.Click += MaterialChanged;
            Studio.Hex.TextChanged += (_, __) =>
            {
                string hex = Studio.Hex.Text.Trim();
                if (hex.Length == 6) hex = "#" + hex;
                if (syncingStudio || !AppearanceOptions.ValidAccent(hex)) return;
                look.Accent = hex.ToUpperInvariant();
                ApplyColors();
                SyncSwatches();
                SaveLookSoon();
            };
            Studio.Hex.LostKeyboardFocus += (_, __) => SyncStudio();
            Studio.Hex.KeyDown += (_, e) =>
            {
                if (e.Key == Key.Enter) { Studio.StyleTab.Focus(); e.Handled = true; }
            };
            foreach (var slider in new[] { Studio.Transparency, Studio.Frost, Studio.PictureVisibility, Studio.Blur })
                slider.ValueChanged += SliderChanged;
            Studio.Glow.Click += (_, __) => { look.Glow = Studio.Glow.IsChecked == true; DrawAmbient(); SaveLookSoon(); };
            Studio.PickPicture.Click += (_, __) =>
            {
                var dialog = new OpenFileDialog
                {
                    Title = "Выбрать фон KittyApp",
                    Filter = "Изображения (*.jpg, *.jpeg, *.png, *.bmp)|*.jpg;*.jpeg;*.png;*.bmp"
                };
                if (dialog.ShowDialog(this) == true) ImportFile(dialog.FileName);
            };
            Studio.PastePicture.Click += (_, __) => PastePicture();
            Studio.RemovePicture.Click += (_, __) => PictureAction(() => SetPicture(null));
            AllowDrop = true;
            PreviewDragOver += (_, e) =>
            {
                if (!e.Data.GetDataPresent(DataFormats.FileDrop)) return;
                e.Effects = busy || Overlay.IsVisible ? DragDropEffects.None : DragDropEffects.Copy;
                e.Handled = true;
            };
            PreviewDrop += (_, e) =>
            {
                if (!e.Data.GetDataPresent(DataFormats.FileDrop)) return;
                e.Handled = true;
                if (busy || Overlay.IsVisible) return;
                if (e.Data.GetData(DataFormats.FileDrop) is string[] files && files.Length == 1)
                {
                    if (!StudioLayer.IsVisible) OpenStudio(this, e);
                    StudioPage(1);
                    ImportFile(files[0]);
                }
                else Notify("Перетащите одно изображение.");
            };
            Studio.Ornaments.Click += (_, __) => { look.Jewelry = Studio.Ornaments.IsChecked == true; EffectsChanged(); };
            Studio.Animate.Click += (_, __) => { look.Motion = Studio.Animate.IsChecked == true; EffectsChanged(); };
            var transitions = new[] { Studio.Fade, Studio.Slide, Studio.Flip };
            var particles = new[] { Studio.None, Studio.Stars, Studio.Snow };
            foreach (var button in transitions)
                button.Click += (_, __) =>
                {
                    look.Transition = Array.IndexOf(transitions, button);
                    SyncStudio();
                    SaveLookSoon();
                    ShowTransition(Workspace);
                };
            foreach (var button in particles)
                button.Click += (_, __) => { look.Particles = Array.IndexOf(particles, button); EffectsChanged(); };
        }

        void BuildSwatches()
        {
            Button Swatch(string label, bool round, Brush brush)
            {
                var sample = new Border
                {
                    Background = brush, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(round ? 15 : 9),
                    Width = round ? 24 : double.NaN, Height = round ? 24 : 47, BorderBrush = BrushFor("Rim")
                };
                var button = new Button
                {
                    Style = (Style)FindResource("Base"), Padding = new Thickness(0), ToolTip = label,
                    Height = round ? 32 : 53, Margin = new Thickness(round ? 0 : 1),
                    Content = sample, HorizontalContentAlignment = round ? HorizontalAlignment.Center : HorizontalAlignment.Stretch
                };
                if (!round) sample.Child = new TextBlock
                {
                    Text = label, FontSize = 12, Margin = new Thickness(8, 0, 0, 6), VerticalAlignment = VerticalAlignment.Bottom
                };
                HoverMotion(button);
                AutomationProperties.SetName(button, label);
                return button;
            }
            for (int i = 0; i < AppearanceOptions.Themes.Length; i++)
            {
                int index = i;
                var theme = AppearanceOptions.Themes[i];
                var button = Swatch(theme.Name, false, new LinearGradientBrush(ParseColor(theme.Base), ParseColor(theme.Light), -48));
                button.Click += (_, __) =>
                {
                    look.Theme = index;
                    look.Accent = null;
                    ApplyColors();
                    DrawAmbient();
                    SyncStudio();
                    SaveLookSoon();
                    Reveal(Ambient, 0, 0, 320);
                };
                Studio.Themes.Children.Add(button);
            }
            foreach (string hex in AccentColors)
            {
                var button = Swatch(hex ?? "Цвет темы", true, hex == null ? Brushes.Transparent : Ink.Color(hex));
                if (hex == null)
                {
                    var sample = (Border)button.Content;
                    sample.Child = new System.Windows.Shapes.Path
                    {
                        Stretch = Stretch.Uniform, Width = 14, Height = 14, Data = (Geometry)FindResource("StarIcon"), Fill = Brushes.White
                    };
                }
                button.Click += (_, __) => { look.Accent = hex; ApplyColors(); SyncStudio(); SaveLookSoon(); };
                Studio.Accents.Children.Add(button);
            }
        }

        void SyncSwatches()
        {
            void Mark(Panel panel, int index)
            {
                for (int i = 0; i < panel.Children.Count; i++)
                {
                    var button = (Button)panel.Children[i];
                    Selector.SetIsSelected(button, i == index);
                    var sample = (Border)button.Content;
                    sample.BorderBrush = i == index ? Brushes.White : BrushFor("Rim");
                    sample.BorderThickness = new Thickness(i == index ? 2 : 1);
                }
            }
            Mark(Studio.Themes, look.Theme);
            Mark(Studio.Accents, Array.IndexOf(AccentColors, look.Accent));
        }

        void SyncStudio()
        {
            syncingStudio = true;
            SyncSwatches();
            Studio.Hex.Text = look.Accent ?? AppearanceOptions.Themes[look.Theme].Accent;
            Studio.Transparency.Value = look.Transparency;
            Studio.Frost.Value = look.Frost;
            Studio.PictureVisibility.Value = look.Visibility;
            Studio.Blur.Value = look.Blur;
            Studio.Ornaments.IsChecked = look.Jewelry;
            Studio.Glow.IsChecked = look.Glow;
            Studio.Animate.IsChecked = look.Motion;
            Studio.TransitionGroup.IsEnabled = look.Motion;
            Studio.TransitionGroup.Opacity = look.Motion ? 1 : .45;
            Studio.GlassTools.Visibility = look.Glass ? Visibility.Visible : Visibility.Collapsed;
            SelectOption(look.Glass ? 0 : 1, Studio.GlassMode, Studio.SolidMode);
            SelectOption(look.Transition, Studio.Fade, Studio.Slide, Studio.Flip);
            SelectOption(look.Particles, Studio.None, Studio.Stars, Studio.Snow);
            syncingStudio = false;
        }

        static void SelectOption(int selectedIndex, params Button[] options)
        {
            for (int i = 0; i < options.Length; i++) Selector.SetIsSelected(options[i], selectedIndex == i);
        }

        void MaterialChanged(object sender, RoutedEventArgs e)
        {
            look.Glass = sender == Studio.GlassMode;
            SyncStudio();
            ApplyColors();
            RefreshGlass();
            SaveLookSoon();
        }

        void EffectsChanged()
        {
            SyncStudio();
            ApplyMotion();
            SaveLookSoon();
        }

        void SliderChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (syncingStudio) return;
            look.Transparency = (int)Studio.Transparency.Value;
            look.Frost = (int)Studio.Frost.Value;
            look.Visibility = (int)Studio.PictureVisibility.Value;
            look.Blur = (int)Studio.Blur.Value;
            if (sender == Studio.Transparency) ApplyColors();
            if (sender == Studio.PictureVisibility || sender == Studio.Blur) UpdateWallpaper();
            updateGlass.Stop();
            updateGlass.Start();
            SaveLookSoon();
        }

        void PictureAction(Action action)
        {
            try { action(); }
            catch (InvalidDataException ex) { Notify(ex.Message); }
            catch (UnauthorizedAccessException) { Notify("Нет доступа к файлу или папке с настройками."); }
            catch (Exception) { Notify("Не удалось загрузить фон. Выберите другой PNG, JPG или BMP."); }
        }

        void ImportFile(string path) => PictureAction(() => SetPicture(AppearanceOptions.ReadPicture(path)));

        void PastePicture()
        {
            PictureAction(() =>
            {
                if (Clipboard.ContainsFileDropList())
                {
                    var items = Clipboard.GetFileDropList();
                    if (items.Count == 1) { ImportFile(items[0]); return; }
                }
                var source = Clipboard.GetImage();
                if (source == null) { Notify("Скопируйте одно изображение или файл."); return; }
                AppearanceOptions.CheckDimensions(source);
                using (var stream = new MemoryStream())
                {
                    var png = new PngBitmapEncoder();
                    png.Frames.Add(BitmapFrame.Create(source));
                    png.Save(stream);
                    SetPicture(stream.ToArray());
                }
            });
        }

        void StudioPage(int index)
        {
            SelectOption(index, Studio.StyleTab, Studio.BackgroundTab, Studio.EffectsTab);
            var pages = new[] { Studio.StylePage, Studio.BackgroundPage, Studio.EffectsPage };
            for (int i = 0; i < pages.Length; i++)
                pages[i].Visibility = i == index ? Visibility.Visible : Visibility.Collapsed;
            Studio.Scroller.ScrollToTop();
            Reveal(pages[index], 0, 5, 210);
        }

        void OpenStudio(object sender, RoutedEventArgs e)
        {
            if (busy || StudioLayer.IsVisible) return;
            if (Overlay.IsVisible && !SettingsPanel.IsVisible) return;
            studioReturn = Keyboard.FocusedElement;
            returnToSettings = Overlay.IsVisible;
            if (returnToSettings)
            {
                Overlay.Visibility = Visibility.Collapsed;
                MainContent.IsEnabled = true;
            }
            HideToast();
            StudioLayer.Visibility = Visibility.Visible;
            StudioPage(0);
            Studio.UpdateLayout();
            Studio.StyleTab.Focus();
            Reveal(Studio, 32, 0, 280);
        }

        void CloseStudio()
        {
            if (studioClosing) return;
            FlushLook();
            if (updateGlass.IsEnabled) RefreshGlass();
            void Finish()
            {
                studioClosing = false;
                StudioLayer.Visibility = Visibility.Collapsed;
                Studio.IsHitTestVisible = true;
                if (returnToSettings)
                {
                    MainContent.IsEnabled = false;
                    Overlay.Visibility = Visibility.Visible;
                    Reveal(Dialog, 0, 7, 180);
                }
                if (studioReturn != null) Keyboard.Focus(studioReturn);
                studioReturn = null;
            }
            if (!Moving) { Finish(); return; }
            studioClosing = true;
            Studio.IsHitTestVisible = false;
            var slide = new TranslateTransform();
            Studio.RenderTransform = slide;
            slide.BeginAnimation(TranslateTransform.XProperty, Tween(0, 24, 155));
            var fade = Tween(Studio.Opacity, 0, 155);
            fade.Completed += (_, __) => Finish();
            Studio.BeginAnimation(OpacityProperty, fade);
        }

        void StudioBackdropClick(object sender, MouseButtonEventArgs e)
        {
            if (e.OriginalSource == StudioLayer) { CloseStudio(); e.Handled = true; }
        }

        bool StudioKeys(KeyEventArgs e)
        {
            if (e.Key == Key.OemComma && Keyboard.Modifiers == ModifierKeys.Control)
            {
                if (StudioLayer.IsVisible) CloseStudio();
                else OpenStudio(this, e);
                return true;
            }
            if (!StudioLayer.IsVisible) return false;
            if (e.Key == Key.Escape) CloseStudio();
            else if (e.Key == Key.V && Keyboard.Modifiers == ModifierKeys.Control && !Studio.Hex.IsKeyboardFocusWithin)
            {
                StudioPage(1);
                PastePicture();
            }
            else return false;
            return true;
        }
    }
}
