using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using static BowCursor.Ink;

namespace BowCursor
{
    internal sealed partial class Companion
    {
        // Share one immutable vector drawing. Only the four narrow edge
        // windows get transparent surfaces, even on a maximized 4K monitor.
        internal static DrawingBrush[] EdgeBrushes(Palette p, Rect frame, Rect[] edges, double scale)
        {
            double w = frame.Width / scale, h = frame.Height / scale;
            var art = Picture(p, w, h, d =>
            {
                d.Dc.DrawRoundedRectangle(null, new Pen(Fade(p.Main, p.Soft, 30), 2.5),
                    new Rect(1.25, 1.25, w - 2.5, h - 2.5), 7, 7);
                d.Heart(8, 8, 12, -16, p.Main, White, 3.8);
                d.Sparkle(23, 5, 6, 9, Gold, White);
                d.Bow(w - 18, h - 9, 24, -8, false, 5);
                d.Heart(7, h - 9, 9, 13, p.Main, White);
                d.Heart(19, h - 6, 6, -8, p.Soft, White);
            }).Drawing;
            return Array.ConvertAll(edges, edge =>
            {
                var brush = new DrawingBrush(art)
                {
                    ViewboxUnits = BrushMappingMode.Absolute,
                    Viewbox = new Rect((edge.Left - frame.Left) / scale, (edge.Top - frame.Top) / scale,
                        edge.Width / scale, edge.Height / scale)
                };
                brush.Freeze();
                return brush;
            });
        }

        internal static DrawingImage Badge(Palette p) => Picture(p, 62, 58, d =>
        {
            d.Oval(31, 31, 25, 24, Fade(p.Mist, p.Tint, 90), White, 4);
            d.Oval(31, 31, 25, 24, null, p.Main, 2);
            d.Kitty(31, 27, 55, -6, true);
            d.Oval(19, 46, 5, 4, White, Plum, 1.7);
            d.Oval(43, 46, 5, 4, White, Plum, 1.7);
            d.Heart(31, 48, 10, 0, p.Main, White, 4);
            d.Heart(10, 9, 11, -18, p.Main, White, 5);
            d.Sparkle(54, 9, 9, -8, Gold, Plum);
        });

        ResourceDictionary menuStyles;

        // Avoid focusable child controls so keyboard input stays in the host app.
        internal Border Panel(Palette p, bool expanded)
        {
            // The desktop badge belongs to the collection. Its popup belongs to the app.
            if (expanded && menuStyles == null) menuStyles = Brand.Styles();
            Brush MenuBrush(string key) => (Brush)menuStyles[key];
            Border Hit(UIElement child, string name, Action click, bool accent = false)
            {
                var normal = accent ? MenuBrush("AccentWash") : Brushes.Transparent;
                var item = new Border { Background = normal, Child = child, CornerRadius = new CornerRadius(10),
                    Cursor = Cursors.Hand };
                AutomationProperties.SetName(item, name);
                item.MouseEnter += (_, __) => { if (expanded) item.Background = MenuBrush("Hover"); else item.Opacity = .88; };
                item.MouseLeave += (_, __) => { item.Background = normal; item.Opacity = 1; };
                bool pressed = false;
                item.MouseLeftButtonDown += (_, e) => { pressed = e.ClickCount == 1; e.Handled = true; };
                item.MouseLeftButtonUp += (_, e) =>
                {
                    if (!pressed) return;
                    pressed = false;
                    e.Handled = true;
                    Act(click);
                };
                return item;
            }
            if (!expanded)
            {
                // The hub and the companion run separately. Read the preference
                // on interaction, never in the window tracking/render loop.
                void SyncLanguage()
                {
                    var choice = AppLanguage.Read(SchemeManager.UserFolder);
                    if (choice != AppLanguage.Choice) AppLanguage.Set(choice);
                }
                void OpenMenu() { SyncLanguage(); menu = true; }
                var badge = Hit(new Image { Source = Badge(p) }, Strings.CompanionMenu, OpenMenu);
                badge.ToolTip = Strings.CompanionHint;
                badge.ToolTipOpening += (_, __) =>
                {
                    SyncLanguage();
                    AutomationProperties.SetName(badge, Strings.CompanionMenu);
                    badge.ToolTip = Strings.CompanionHint;
                };
                badge.MouseRightButtonUp += (_, __) => Act(OpenMenu);
                return badge;
            }
            var list = new StackPanel();
            var header = new DockPanel { Height = 50, Margin = new Thickness(4, 0, 0, 3) };
            header.Children.Add(new Image { Source = Badge(p), Width = 45 });
            var close = Hit(new TextBlock { Text = "×", FontSize = 21, Width = 28, Foreground = MenuBrush("Muted"),
                VerticalAlignment = VerticalAlignment.Center, TextAlignment = TextAlignment.Center }, Strings.Minimize, () => { });
            DockPanel.SetDock(close, Dock.Right);
            header.Children.Add(close);
            var title = Brand.Wordmark(menuStyles, 18);
            title.Margin = new Thickness(9, 0, 0, 0);
            header.Children.Add(title);
            list.Children.Add(header);
            void Row(string caption, string role, Action action, bool accent = false)
            {
                var line = new StackPanel { Height = 33, Orientation = Orientation.Horizontal, Margin = new Thickness(7, 0, 0, 0) };
                line.Children.Add(new Image { Source = ShellIconMap.Preview(role, p, 23), Width = 23 });
                line.Children.Add(new TextBlock { Text = caption, FontSize = 13, Foreground = MenuBrush("Ink"),
                    FontWeight = accent ? FontWeights.SemiBold : FontWeights.Normal,
                    VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(9, 0, 0, 0) });
                list.Children.Add(Hit(line, caption, action, accent));
            }
            Row(Strings.OpenKittyApp, "hub", openHub, true);
            Row(Strings.Documents.Text, "documents", () => OpenFolder(Environment.SpecialFolder.MyDocuments));
            Row(Strings.Pictures.Text, "pictures", () => OpenFolder(Environment.SpecialFolder.MyPictures));
            Row(Strings.MoveToCorner, "desktop", () => corner = (corner + 1) % 4);
            Row(Strings.HideUntilSwitch, "app", () => hidden = active);
            Row(Strings.DisableDecor, "settings", () => { disable(); Close(); });
            return new Border { CornerRadius = new CornerRadius(16), Background = MenuBrush("Surface"), BorderBrush = MenuBrush("Hairline"),
                BorderThickness = new Thickness(1), Padding = new Thickness(8), Child = list };
        }
    }
}
