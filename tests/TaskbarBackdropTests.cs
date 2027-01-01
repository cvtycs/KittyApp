using System;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using BowCursor;

static partial class Checks
{
    static byte[] RenderButtonStrip(double scale, params ImageSource[] layers)
    {
        int width = (int)Math.Round(layers[0].Width * scale);
        int height = (int)Math.Round(layers[0].Height * scale);
        var visual = new DrawingVisual();
        using (var dc = visual.RenderOpen())
            foreach (var image in layers)
                dc.DrawImage(image, new Rect(0, 0, width, height));
        var target = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
        target.Render(visual);
        var pixels = new byte[width * height * 4];
        target.CopyPixels(pixels, width * 4, 0);
        return pixels;
    }

    static void TaskbarBackdropTests()
    {
        ShellProbeTests();
        GutterColorTests();
        var p = Catalog.Palettes.Single(c => c.Key == "vesper-v1-silver");
        var roles = new[] { "steam", "notion", "happ", "spotify", "telegram", "xampp", "codex", "hub", null };
        int width = roles.Length * 44;
        foreach (var scale in new[] { 1, 1.25, 1.5, 1.75, 2, 2.5, 3 })
        foreach (int height in new[] { 36, 40, 48, 56 })
        foreach (int inset in new[] { 0, 2 })
        {
            var bar = new Rect(-width * scale, 0, width * scale, height * scale);
            var buttons = roles.Select((role, i) => new TaskbarTrim.ButtonInfo(
                new Rect(bar.Left + i * 44 * scale, inset * scale, 44 * scale, bar.Height - 2 * inset * scale),
                "Taskbar.TaskListButtonAutomationPeer", role == null ? "unknown" :
                role == "hub" ? "KittyApp" : role == "xampp" ? "xampp-control" :
                role == "codex" ? "openai.codex" : role)).ToArray();
            var slots = TaskbarTrim.Slots(bar, scale, buttons);
            Check(slots.Select(s => s.Role).SequenceEqual(roles), "Vesper shell roles");
            var tones = slots.Select((s, i) => i % 2 == 0 ? Color.FromRgb(50, 51, 52) :
                Color.FromRgb(238, 239, 240)).ToArray();
            var fallback = TaskbarBackdrop.Read(IntPtr.Zero, bar, scale, slots, null);
            Check(fallback.Last().A == 0 && fallback.Take(roles.Length - 1).All(c => c.A == 255),
                "A missing backdrop sample must never expose the old logo");
            var retry = TaskbarBackdrop.Read(IntPtr.Zero, bar, scale, slots, tones);
            Check(tones.Take(roles.Length - 1).SequenceEqual(retry.Take(roles.Length - 1)),
                "Preserve the previous tone during occlusion");
            foreach (var layout in new[] { (extra: 0, top: false), (extra: 32, top: true), (extra: 32, top: false) })
            {
                int offset = layout.top ? 0 : layout.extra;
                var mask = TaskbarBackdrop.Picture(p, width, height + layout.extra, offset, slots, tones);
                var art = TaskbarTrim.Draw(p, width, height, Rect.Empty, layout.top, slots, true, false, layout.extra);
                var pixels = RenderButtonStrip(scale, mask, art);
                var flat = RenderButtonStrip(scale, mask);
                int stride = (int)bar.Width * 4;
                for (int i = 0; i < slots.Length; ++i)
                {
                    var icon = slots[i].Icon;
                    var point = TaskbarBackdrop.Gutter(bar, scale, icon);
                    Check(buttons[i].Bounds.Contains(new Point(point.X, point.Y)) &&
                        point.X < bar.X + icon.Left * scale, "Read only the taskbar gutter");
                    int x = (int)Math.Round((icon.X + icon.Width / 2) * scale);
                    int y = (int)Math.Round((offset + icon.Y + icon.Height / 2) * scale);
                    int center = y * stride + x * 4;
                    int radius = (int)(12 * scale);
                    byte alpha = (byte)(roles[i] == null ? 0 : 255);
                    for (int dy = -radius; dy < radius; ++dy)
                        for (int dx = -radius; dx < radius; ++dx)
                        {
                            int index = center + dy * stride + dx * 4 + 3;
                            if (pixels[index] != alpha || flat[index] != alpha)
                                throw new Exception($"Leaking logo {roles[i]} at {scale}x {height} DIP, ({dx}, {dy}), alpha {flat[index]}");
                        }
                    if (alpha != 0)
                    {
                        Check(flat[center] == tones[i].B && flat[center+1] == tones[i].G && flat[center+2] == tones[i].R,
                            "Preserve the requested background tone");
                        int gutter = (point.Y + (int)(offset * scale)) * stride + (point.X - (int)bar.X) * 4;
                        Check(pixels[gutter+3] == 0, "Never sample our own overlay");
                    }
                    int line = (int)Math.Round((height + offset - 3) * scale);
                    Check(pixels[line * stride + x * 4 + 3] == 0, "Keep running indicators uncovered");
                }
            }
        }
        Check(TaskbarBackdrop.Close(Color.FromRgb(51, 50, 52), Color.FromRgb(50, 53, 50)) &&
            !TaskbarBackdrop.Close(Color.FromRgb(51, 50, 52), Color.FromRgb(62, 63, 64)),
            "Ignore dithering, but retain active button highlights");
        Console.WriteLine("OK    Taskbar: solid 24-DIP logo coverage, compact buttons, indicators, 7 scales, 4 heights, both edges, light and dark.");
    }

    [System.Runtime.InteropServices.DllImport("gdi32.dll")]
    static extern bool SetPixelV(IntPtr dc, int x, int y, uint rgb);

    static void GutterColorTests()
    {
        // A memory DC with deliberately different gutter colors exercises
        // the real GDI transfer without reading the user's display.
        using (var row = new System.Drawing.Bitmap(744, 3))
        {
            using (var graphics = System.Drawing.Graphics.FromImage(row))
            {
                var dc = graphics.GetHdc();
                try
                {
                    // Set values in the DC itself, since GetHdc may return a
                    // temporary drawing surface independent of the bitmap.
                    Check(SetPixelV(dc, 7, 1, 0x2D8215) && SetPixelV(dc, 91, 1, 0xD8F0F2) &&
                        SetPixelV(dc, 741, 1, 0xC7152C), "Set synthetic taskbar colors");
                    var colors = new Color[5];
                    TaskbarBackdrop.ReadRow(dc, 1, new[] { (7, 1), (91, 3), (741, 4) }, colors);
                    Check(colors[0].A == 0 && colors[1] == Color.FromRgb(21, 130, 45) &&
                        colors[2].A == 0 && colors[3] == Color.FromRgb(242, 240, 216) &&
                        colors[4] == Color.FromRgb(44, 21, 199), "Gutter colors: " + string.Join(", ", colors));
                    TaskbarBackdrop.ReadRow(dc, 1, new[] { (91, 0) }, colors);
                    Check(colors[0] == colors[3], "Single button and batch reads must agree");
                }
                finally { graphics.ReleaseHdc(dc); }
            }
        }
    }

    static void ShellProbeTests()
    {
        foreach (int timeout in new[] { 800, 3000 })
        {
            var first = new TaskCompletionSource<int>();
            var second = new TaskCompletionSource<int>();
            var active = first.Task;
            Task slow = null;
            Check(!ShellProbe.Retire(ref active, ref slow, timeout, timeout) && active == first.Task && slow == null,
                "Do not replace an on-time query");
            Check(ShellProbe.Retire(ref active, ref slow, timeout + 1, timeout) && active == null && slow == first.Task,
                "A blocked shell provider must allow a retry");
            active = second.Task;
            for (int i = 1; i < 200; ++i)
                Check(!ShellProbe.Retire(ref active, ref slow, 2 * timeout + i, 2 * timeout) && active == second.Task,
                    "Bound the number of unresponsive calls");
            first.SetResult(1);
            Check(ShellProbe.Retire(ref active, ref slow, 3 * timeout, 2 * timeout) && slow == second.Task,
                "Never return retired data, even if a second query was slow");
            active = Task.FromResult(3);
            second.SetException(new TimeoutException());
            Check(!ShellProbe.Retire(ref active, ref slow, 3 * timeout + 1, 4 * timeout) &&
                slow == null && active.Result == 3, "A late failure does not invalidate a new layout");
        }
        Console.WriteLine("OK    Shell recovery: bounded retries, late results and faults.");
    }
}
