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
            for (int corner = 0; corner < 4; corner++)
                foreach (bool expanded in new[] { false, true })
                {
                    var position = Companion.Place(work, work, scale, corner, expanded);
                    Check(work.Contains(position) && position.Top > work.Top + 48 * scale, "Companion overlaps screen or title bar");
                    var frame = new Rect(-1900, 200, 980, 900);
                    position = Companion.Place(frame, work, scale, corner, expanded);
                    Check(!frame.IntersectsWith(position), "Companion should prefer the outside edge");
                }

        // Offscreen render only. No timer, native window tracking or registration.
        var p = Palette.All[0];
        var pet = new Companion(() => p, () => { }, () => { }, () => Decorations.Explorer);
        try
        {
            var canvas = new Canvas { Background = Brushes.White };
            canvas.Children.Add(new Companion.Trim { Palette = p, Width = 370, Height = 310 });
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
        Console.WriteLine("OK    Companion: four corners, mixed DPI, second monitor, compact and expanded.");
    }
}
