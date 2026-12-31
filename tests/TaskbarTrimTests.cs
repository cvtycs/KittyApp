using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using BowCursor;

static partial class Checks
{
    static void TaskbarTrimTests()
    {
        var monitor = new Rect(-1920, 0, 1920, 1080);
        var work = new Rect(-1920, 0, 1920, 1008);
        var bar = new Rect(-1920, 1008, 1920, 72);
        Check(TaskbarTrim.Visible(bar, monitor, work, work), "Visible bottom bar on a secondary display");
        Check(!TaskbarTrim.Visible(bar, monitor, work, monitor), "Covering foreground hides trim");
        Check(!TaskbarTrim.Visible(bar, monitor, monitor, work), "Auto-hide does not reserve taskbar space");
        Check(TaskbarTrim.Visible(new Rect(-1920, 0, 72, 1080), monitor,
            new Rect(-1848, 0, 1848, 1080), Rect.Empty), "Left-docked taskbar");
        var occupied = new[] { new Rect(-1300, 1008, 840, 72), new Rect(-288, 1008, 288, 72) };
        var free = TaskbarTrim.Gap(bar, 1.5, occupied);
        Check(!free.IsEmpty && free.Left >= 92 && bar.Left + free.Right * 1.5 < occupied[0].Left, "Taskbar gap at 150%");
        Check(TaskbarTrim.Gap(bar, 1.5, new[] { bar, occupied[0] }).IsEmpty, "No mascot on crowded bar");
        Check(TaskbarTrim.Gap(bar, 1.5, Array.Empty<Rect>()).IsEmpty, "No mascot without shell bounds");

        const string app = "Taskbar.TaskListButtonAutomationPeer";
        var buttons = new[] {
            new TaskbarTrim.ButtonInfo(new Rect(-1200, 1008, 66, 72), app, "Appid: Microsoft.Windows.Explorer"),
            new TaskbarTrim.ButtonInfo(new Rect(-1100, 1008, 66, 72), "SystemTray.NormalButton", "Appid: Chrome"),
            new TaskbarTrim.ButtonInfo(new Rect(-1000, 1008, 132, 72), app),
            new TaskbarTrim.ButtonInfo(new Rect(-900, 1008, 66, 72), app, "Appid: Example.Unknown"),
            new TaskbarTrim.ButtonInfo(new Rect(-800, 1008, 66, 72), "ToggleButton", "Appid: Chrome"),
            new TaskbarTrim.ButtonInfo(new Rect(-10, 1008, 66, 72), app),
            new TaskbarTrim.ButtonInfo(new Rect(300, 1008, 66, 72), app)
        };
        var slots = TaskbarTrim.Slots(bar, 1.5, buttons);
        Check(slots.Length == 2 && slots[0].Role == "explorer" && slots[1].Role == null,
            "App buttons only, excluding tray, labels, clipping and other monitors");
        Check(slots[0].Plate == new Rect(486, 8, 32, 32) && slots[1].Plate == new Rect(686, 8, 32, 32),
            "Plate centers and running indicators at 150%");
        var transition = new TaskbarTrim.ButtonInfo(buttons[0].Bounds, app, "Appid: MSEdge.UserData.Profile1");
        Check(transition.Role == "edge" && TaskbarTrim.Slots(bar, 1.5, new[] { buttons[0], transition }).Length == 0,
            "Skip ambiguous shell animation frames");
        var trim = TaskbarTrim.Draw(Palette.All[0], 1280, 48, free, false, slots);
        Check(trim.IsFrozen && trim.Width == 1280 && trim.Height == 48, "Trim with app button ribbons");
        var icons = TaskbarTrim.Draw(Palette.All[0], 1280, 48, free, slots: slots, replaceIcons: true, lace: false);
        var pixels = new byte[1280 * 48 * 4];
        void RenderTrim(DrawingImage artwork)
        {
            var test = new DrawingVisual();
            using (var dc = test.RenderOpen()) dc.DrawImage(artwork, new Rect(0, 0, 1280, 48));
            var bitmap = new RenderTargetBitmap(1280, 48, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(test);
            bitmap.CopyPixels(pixels, 1280 * 4, 0);
        }
        byte Alpha(int x, int y) => pixels[(y * 1280 + x) * 4 + 3];
        RenderTrim(trim);
        Check(Alpha(502, 24) < 40 && Alpha(702, 24) < 40, "Lace alone never replaces app icons");
        RenderTrim(icons);
        for (int y = 12; y < 36; y++)
            for (int x = 490; x < 514; x++)
                Check(Alpha(x, y) == 255, "Opaque plate over the native app icon");
        Check(Alpha(702, 24) == 0 && Alpha(686, 24) != 0, "Unknown app keeps its original icon inside a themed frame");
        Check(Alpha(502, 45) == 0 && Alpha(569, 24) == 0 && Alpha(30, 2) == 0, "Icons-only leaves tray, indicators and lace clear");
        var drag = new TaskbarTrim.DragState();
        drag.Sample(new Point(310, 1050), true);
        drag.Sample(new Point(311, 1050), true);
        Check(!drag.Moving, "A click doesn't hide icons");
        drag.Sample(new Point(330, 1050), true);
        drag.Sample(new Point(310, 1050), true);
        Check(drag.Moving, "Hide swapped icons until drag ends");
        drag.Sample(new Point(310, 1050), false);
        Check(!drag.Pressed && !drag.Moving, "Resume after drop");
        var visual = new DrawingVisual();
        using (var dc = visual.RenderOpen())
        {
            for (int i = 0; i < Palette.All.Length; ++i)
            {
                var row = new Rect(0, i * 48, 660, 48);
                var art = TaskbarTrim.Preview(Palette.All[i], replaceIcons: true);
                Check(art.IsFrozen && art.Width == row.Width && art.Height == row.Height, "Trim preview bounds");
                dc.DrawRectangle(i % 2 == 0 ? Ink.Color("#FFF6FB") : Ink.Color("#242432"), null, row);
                dc.DrawImage(art, row);
            }
        }
        Png(visual, "artifacts/TaskbarTrim.png", 660, Palette.All.Length * 48);
        Console.WriteLine("OK    Taskbar: six previews, DPI, icon masking, unknown apps, drag, fullscreen, auto-hide and tray.");
    }
}
