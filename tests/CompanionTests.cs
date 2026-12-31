using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using BowCursor;

static partial class Checks
{
    static void CompanionTests()
    {
        var work = new Rect(-2560, 40, 2560, 1400);
        foreach (var scale in new[] { 1, 1.25, 1.5, 2.0 })
        {
            double area = 0;
            var edges = Companion.Edges(work, scale);
            for (int i = 0; i < edges.Length; i++)
            {
                var edge = edges[i];
                Check(work.Contains(edge), "Trim stays on the active monitor");
                area += edge.Width * edge.Height;
                for (int j = 0; j < i; j++)
                {
                    var overlap = Rect.Intersect(edges[j], edge);
                    Check(overlap.IsEmpty || overlap.Width == 0 || overlap.Height == 0, "No double-painted corners");
                }
            }
            Check(area < work.Width * work.Height * .07, "No full-window layered surface");
            for (int corner = 0; corner < 4; corner++)
                foreach (bool expanded in new[] { false, true })
                {
                    var position = Companion.Place(work, work, scale, corner, expanded);
                    Check(work.Contains(position) && position.Top > work.Top + 48 * scale, "Companion overlaps screen or title bar");
                    var frame = new Rect(-1900, 200, 980, 900);
                    position = Companion.Place(frame, work, scale, corner, expanded);
                    Check(!frame.IntersectsWith(position), "Companion should prefer the outside edge");
                }
        }

        var motion = new Companion.FrameMotion();
        Check(motion.Ready(false, work, 0), "First foreground window appears immediately");
        for (int i = 1; i <= 120; i++)
            Check(!motion.Ready(true, Rect.Empty, i * 32), "No frames during native move/size, even when paused");
        Check(!motion.Ready(false, work, 3872) && motion.Ready(false, work, 3936), "Frame returns after drop");
        var moving = work;
        for (int i = 1; i <= 100; i++)
        {
            moving.Offset(3, -2);
            moving.Width += 1;
            Check(!motion.Ready(false, moving, 4000 + i * 32), "No redraws during animated resize");
        }
        Check(motion.Ready(false, moving, 7296), "Restore after animated resize");
        motion.Reset();
        Check(motion.Ready(false, work, 7300), "New foreground window is independent");

        // Offscreen render only. No timer, native window tracking or registration.
        var p = Palette.All[0];
        var pet = new Companion(() => p, () => { }, () => { }, () => Decorations.Explorer);
        try
        {
            var canvas = new Canvas { Background = Brushes.White };
            var bounds = new Rect(0, 0, 370, 310);
            var strips = Companion.Edges(bounds, 1);
            var art = Companion.EdgeBrushes(p, bounds, strips, 1);
            for (int i = 0; i < strips.Length; i++)
            {
                var piece = strips[i];
                Check(art[i].IsFrozen && art[i].Drawing == art[0].Drawing, "Reuse one frozen drawing");
                var edge = new Border { Background = art[i], Width = piece.Width, Height = piece.Height };
                Canvas.SetLeft(edge, piece.Left); Canvas.SetTop(edge, piece.Top);
                canvas.Children.Add(edge);
            }
            var compact = pet.Panel(p, false);
            compact.Width = 62; compact.Height = 58;
            Canvas.SetLeft(compact, 34); Canvas.SetTop(compact, 125);
            canvas.Children.Add(compact);
            var menu = pet.Panel(p, true);
            Canvas.SetLeft(menu, 120); Canvas.SetTop(menu, 20);
            menu.Width = 228; menu.Height = 270;
            canvas.Children.Add(menu);
            canvas.Measure(new Size(370, 310));
            canvas.Arrange(new Rect(0, 0, 370, 310));
            canvas.UpdateLayout();
            Png(canvas, "artifacts/Companion.png", 370, 310);
        }
        finally { pet.Close(); }
        Console.WriteLine("OK    Companion: move/resize suppression, thin edges, mixed DPI and menus.");
    }
}
