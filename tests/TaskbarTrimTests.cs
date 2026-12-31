using System;
using System.Windows;
using System.Windows.Media;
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

        var visual = new DrawingVisual();
        using (var dc = visual.RenderOpen())
        {
            for (int i = 0; i < Palette.All.Length; ++i)
            {
                var row = new Rect(0, i * 48, 660, 48);
                var art = TaskbarTrim.Preview(Palette.All[i]);
                Check(art.IsFrozen && art.Width == row.Width && art.Height == row.Height, "Trim preview bounds");
                dc.DrawRectangle(i % 2 == 0 ? Ink.Color("#FFF6FB") : Ink.Color("#242432"), null, row);
                dc.DrawImage(art, row);
            }
        }
        Png(visual, "artifacts/TaskbarTrim.png", 660, Palette.All.Length * 48);
        Console.WriteLine("OK    Taskbar: six previews, DPI, vertical and fullscreen, auto-hide, crowded tray.");
    }
}
