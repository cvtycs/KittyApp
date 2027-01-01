using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using BowCursor;

static partial class Checks
{
    static void CheckFrameContinuity(IntPtr host)
    {
        var state = new Companion.FrameGuard();
        var other = new IntPtr(4321);
        const Decorations explorer = Decorations.Explorer;
        Check(state.Resolve(host, Decorations.None, false, 0) &&
            !state.Resolve(host, Decorations.None, false, 50) &&
            state.Resolve(host, Decorations.None, false, 100) &&
            !state.Resolve(host, Decorations.None, false, 200) &&
            !state.Resolve(host, explorer, true, 5000),
            "Retry an initializing window without rechecking a recognized Explorer on every move");
        Check(!state.Resolve(IntPtr.Zero, explorer, true, 5010) && !state.Resolve(host, explorer, true, 5060) &&
            !state.Resolve(IntPtr.Zero, explorer, true, 5200) && state.Resolve(other, explorer, true, 5201),
            "Ignore an empty focus sample but switch immediately to a real foreground window");
        Check(!state.Resolve(IntPtr.Zero, explorer, true, 5300) &&
            state.Resolve(IntPtr.Zero, explorer, true, 5500), "A missing foreground cannot leave a permanent badge");
        Check(state.Resolve(host, Decorations.None, false, 5600) &&
            state.Resolve(IntPtr.Zero, explorer, false, 5601), "Disabling decorations skips focus grace");

        const Companion.FrameStatus ready = Companion.FrameStatus.Ready, pending = Companion.FrameStatus.Pending;
        Check(!state.KeepBounds(host, pending, 0), "Never invent initial frame bounds");
        state.KeepBounds(host, ready, 10);
        Check(state.KeepBounds(host, pending, 20) && state.KeepBounds(host, pending, 120) &&
            !state.KeepBounds(host, pending, 220) && !state.KeepBounds(host, pending, 221),
            "Keep a frame across a short DWM failure, without extending the deadline on retries");
        state.KeepBounds(host, ready, 230);
        Check(!state.KeepBounds(other, pending, 240), "Never show a stale frame over a different window");
        state.KeepBounds(host, ready, 250);
        Check(!state.KeepBounds(host, Companion.FrameStatus.Hidden, 260) &&
            !state.KeepBounds(host, pending, 261), "Closing or minimizing clears the frame immediately");
    }

    static void CompanionTests()
    {
        using (var self = System.Diagnostics.Process.GetCurrentProcess())
            Check(Companion.ProcessName(self.Id) == self.ProcessName &&
                Companion.ProcessName(0).Length == 0 && Companion.ProcessName(-1).Length == 0,
                "Identify the window owner without exposing a path or guessing missing processes");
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

        var host = new IntPtr(1234);
        CheckFrameContinuity(host);
        Check(Companion.IsFrameEvent(host, host, 0, 0) &&
            !Companion.IsFrameEvent(host, new IntPtr(5678), 0, 0) &&
            !Companion.IsFrameEvent(host, host, -4, 0) &&
            !Companion.IsFrameEvent(host, host, 0, 3) &&
            !Companion.IsFrameEvent(IntPtr.Zero, IntPtr.Zero, 0, 0),
            "Only location events for the actual decorated frame should move it");

        var motion = new Companion.FrameMotion();
        var palette = Palette.All[0];
        var moving = new Rect(-1850, 200, 980, 620);
        Check(motion.NeedsArt(moving.Size, 1, palette, 0), "Create initial frame artwork");
        for (int i = 1; i <= 240; i++)
        {
            moving.Offset(1, 1);
            Check(!motion.NeedsArt(moving.Size, 1, palette, i * 8), "Never repaint artwork for a plain translation");
            var strips = Companion.Edges(moving, 1);
            Check(strips[0].Top == moving.Top && strips[1].Bottom == moving.Bottom &&
                strips[2].Left == moving.Left && strips[3].Right == moving.Right &&
                Companion.Place(moving, work, 1, 0, false).Left == moving.Right + 3,
                "Every drag step has a complete frame and badge");
        }
        for (int i = 1; i <= 100; i++)
        {
            moving.Width += 1;
            Check(!motion.NeedsArt(moving.Size, 1, palette, 2000 + i * 16),
                "Reuse artwork during resize while the strips stretch");
            Check(Companion.Edges(moving, 1)[3].Right == moving.Right, "Resize retains the right edge");
        }
        Check(motion.NeedsArt(moving.Size, 1, palette, 3700) && !motion.NeedsArt(moving.Size, 1, palette, 3800),
            "Repaint once when resizing settles");
        Check(motion.NeedsArt(moving.Size, 1.5, palette, 3801) && motion.NeedsArt(moving.Size, 1.5, Palette.All[1], 3802),
            "Refresh artwork immediately for DPI and color changes");
        foreach (var scale in new[] { 1, 1.25, 1.5, 1.75, 2 })
        foreach (int side in new[] { 0, 1 })
        {
            Rect previous = Rect.Empty;
            for (int gap = 160; gap >= 0; gap--)
            {
                moving.X = side == 0 ? work.Right - moving.Width - gap : work.Left + gap;
                var badge = Companion.Place(moving, work, scale, side, false);
                Check(work.Contains(badge) && (previous.IsEmpty || Math.Abs(previous.Left - badge.Left) <= 1),
                    "The badge slides into the work area instead of jumping to the opposite side");
                previous = badge;
            }
        }
        CompanionBatchTests();

        // Offscreen render only. No timer, native window tracking or registration.
        var p = Palette.All[0];
        var pet = new Companion(() => (p, Decorations.Explorer, null), () => { }, () => { });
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
            void RenderMenu(string path)
            {
                var menu = pet.Panel(p, true);
                Canvas.SetLeft(menu, 120); Canvas.SetTop(menu, 20);
                menu.Width = 228; menu.Height = 270;
                canvas.Children.Add(menu);
                canvas.Measure(bounds.Size);
                canvas.Arrange(bounds);
                canvas.UpdateLayout();
                Png(canvas, path, 370, 310);
                canvas.Children.Remove(menu);
            }
            RenderMenu("artifacts/Companion.png");
            var language = AppLanguage.Choice;
            AppLanguage.Set(LanguageChoice.English);
            try { RenderMenu("artifacts/English-companion.png"); }
            finally { AppLanguage.Set(language); }
        }
        finally { pet.Close(); }
        Console.WriteLine("OK    Companion: continuous drag, resize, thin edges, mixed DPI and menus.");
    }
}
