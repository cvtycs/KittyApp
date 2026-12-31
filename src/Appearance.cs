using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace BowCursor
{
    public partial class MainWindow
    {
        AppearanceOptions look;
        BitmapSource picture;
        string AppearanceFolder => preferences == null ? null : Path.GetDirectoryName(preferences);
        string PicturePath => AppearanceFolder == null ? null : Path.Combine(AppearanceFolder, AppearanceOptions.PictureName);
        readonly DispatcherTimer saveLook = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(300) };
        readonly DispatcherTimer updateGlass = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(90) };
        static Color ParseColor(string hex) => (Color)ColorConverter.ConvertFromString(hex);
        static Color Mix(Color a, Color b, double t)
        {
            byte Blend(byte x, byte y) => (byte)Math.Round(x + (y - x) * t);
            return Color.FromRgb(Blend(a.R, b.R), Blend(a.G, b.G), Blend(a.B, b.B));
        }
        static Color Alpha(Color c, double opacity) => Color.FromArgb((byte)Math.Round(255 * opacity), c.R, c.G, c.B);

        // Buttons created in code and XAML resources share the same live brushes.
        void Paint(string key, Color color)
        {
            var brush = Resources[key] as SolidColorBrush;
            if (brush == null || brush.IsFrozen) Resources[key] = new SolidColorBrush(color);
            else brush.Color = color;
        }

        void ApplyColors()
        {
            var theme = AppearanceOptions.Themes[look.Theme];
            var floor = ParseColor(theme.Base);
            var light = ParseColor(theme.Light);
            var accent = ParseColor(look.Accent ?? theme.Accent);
            // Maintain readable labels and focus outlines even for near-black custom accents.
            double brightness = .2126 * accent.R + .7152 * accent.G + .0722 * accent.B;
            if (brightness < 152) accent = Mix(accent, Colors.White, (152 - brightness) / (255 - brightness));
            var panel = Mix(floor, light, .135);
            var sheet = Mix(floor, light, .103);
            double alpha = look.Glass ? 1 - look.Transparency / 100d : 1;
            Paint("CanvasBrush", floor);
            Paint("Accent", accent);
            Paint("ActionInk", Mix(floor, Colors.Black, .4));
            Paint("AccentWash", Mix(panel, accent, .18));
            Paint("TileActive", accent);
            Paint("Ink", ParseColor("#FAFAFD"));
            Paint("Muted", Mix(ParseColor("#CED0DB"), light, .13));
            Paint("Sheet", Alpha(sheet, picture == null ? 1 : .75 + alpha * .25));
            Paint("Surface", Alpha(panel, alpha));
            Paint("Sidebar", Alpha(Mix(floor, light, .08), alpha));
            Paint("Hover", Mix(panel, Colors.White, .12));
            Paint("Raised", Mix(sheet, Colors.White, .07));
            Paint("Hairline", Mix(sheet, Colors.White, .16));
            Paint("Rim", Alpha(Colors.White, look.Glass ? .17 : .11));
            UpdateBackground();
        }

        // A low-contrast wash and hairline waves leave the workspace open for a personal wallpaper.
        void DrawAmbient()
        {
            if (!look.Glow) { Ambient.Background = null; return; }
            var theme = AppearanceOptions.Themes[look.Theme];
            var light = ParseColor(theme.Light);
            var silver = Mix(light, Colors.White, .56);
            var area = new Rect(0, 0, 1200, 800);
            var drawing = new DrawingGroup { ClipGeometry = new RectangleGeometry(area) };
            using (var dc = drawing.Open())
            {
                void Glow(double x, double y, double rx, double ry, double opacity)
                {
                    var center = new Point(x, y);
                    var wash = new RadialGradientBrush(Alpha(light, opacity), Alpha(light, 0))
                    {
                        Center = center, GradientOrigin = center, RadiusX = rx, RadiusY = ry
                    };
                    dc.DrawRectangle(wash, null, area);
                }
                Glow(.92, .23, .79, .84, .40);
                Glow(.05, .72, .66, .72, .23);
                Glow(.61, .77, .35, .29, .16);
                for (int i = 0; i < 21; i++)
                {
                    var line = new StreamGeometry();
                    using (var path = line.Open())
                    {
                        path.BeginFigure(new Point(-30, 452 + i * 7), false, false);
                        path.BezierTo(new Point(310, 428 + i * 3), new Point(501, 810 - i * 10),
                            new Point(843, 573 + i * 3), true, true);
                        path.BezierTo(new Point(1030, 434 + i * 15), new Point(1137, 471 + i * 3),
                            new Point(1220, 308 + i * 9), true, true);
                    }
                    var strand = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 0) };
                    strand.GradientStops.Add(new GradientStop(Alpha(silver, 0), .1));
                    strand.GradientStops.Add(new GradientStop(Alpha(silver, .105), .52));
                    strand.GradientStops.Add(new GradientStop(Alpha(silver, .035), .69));
                    strand.GradientStops.Add(new GradientStop(Alpha(silver, .14), 1));
                    dc.DrawGeometry(null, new Pen(strand, .85), line);
                }
            }
            var brush = new DrawingBrush(drawing) { Stretch = Stretch.Fill };
            brush.Freeze();
            Ambient.Background = brush;
        }

        void ApplyPicture()
        {
            var brush = picture == null ? null : new ImageBrush(picture) { Stretch = Stretch.UniformToFill };
            brush?.Freeze();
            Wallpaper.Background = brush;
            Studio.PicturePreview.Background = brush ?? (Brush)new SolidColorBrush(Color.FromArgb(48, 0, 0, 0));
            bool hasImage = picture != null;
            Wallpaper.Visibility = Studio.ChangePicture.Visibility = hasImage ? Visibility.Visible : Visibility.Collapsed;
            Studio.EmptyPicture.Visibility = Studio.FrostHint.Visibility = hasImage ? Visibility.Collapsed : Visibility.Visible;
            Studio.PictureTools.IsEnabled = Studio.RemovePicture.IsEnabled = hasImage;
            Studio.PictureTools.Opacity = hasImage ? 1 : .45;
            UpdateWallpaper();
            RefreshGlass();
        }

        void UpdateWallpaper()
        {
            Wallpaper.Opacity = look.Visibility / 100d;
            Wallpaper.Effect = picture != null && look.Blur > 0 ?
                new BlurEffect { Radius = look.Blur, KernelType = KernelType.Gaussian } : null;
            Ambient.Opacity = picture != null ? 1 - Wallpaper.Opacity : 1;
        }

        void RefreshGlass()
        {
            updateGlass.Stop();
            double radius = look.Glass && look.Transparency > 0 && look.Frost > 0 ?
                Math.Sqrt(look.Frost * look.Frost + look.Blur * look.Blur) : 0;
            GlassBorder.SetBackdrop(Frame, picture, Wallpaper.Opacity, radius);
        }

        internal void SetPicture(byte[] bytes)
        {
            var decoded = bytes == null ? null : AppearanceOptions.Decode(bytes);
            if (AppearanceFolder != null)
            {
                if (decoded == null) { if (File.Exists(PicturePath)) File.Delete(PicturePath); }
                else
                {
                    Directory.CreateDirectory(AppearanceFolder);
                    LocalFiles.AtomicWrite(PicturePath, bytes, true);
                }
            }
            picture = decoded;
            ApplyColors();
            ApplyPicture();
        }

        void SaveLookSoon()
        {
            saveLook.Stop();
            saveLook.Start();
        }

        void FlushLook()
        {
            if (!saveLook.IsEnabled) return;
            saveLook.Stop();
            try { look.Write(AppearanceFolder); }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                if (IsVisible) Notify("Не удалось сохранить оформление окна.");
            }
        }

        void RestoreLook(bool save)
        {
            saveLook.Stop();
            look = new AppearanceOptions();
            picture = null;
            ApplyLook();
            FitNavigation(false);
            if (save) SaveLookSoon();
        }

        void ApplyLook()
        {
            ApplyColors();
            DrawAmbient();
            ApplyPicture();
            SyncStudio();
            ApplyMotion();
        }
    }
}
