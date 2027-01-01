using System;
using System.Linq;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using BowCursor;

static partial class Checks
{
    static void TaskbarTrimTests()
    {
        TaskbarVisibilityTests();
        var monitor = new Rect(-1920, 0, 1920, 1080);
        var work = new Rect(-1920, 0, 1920, 1008);
        var bar = new Rect(-1920, 1008, 1920, 72);
        Check(TaskbarTrim.Visible(bar, monitor, work, work), "Visible bottom bar on a secondary display");
        Check(!TaskbarTrim.Visible(bar, monitor, work, monitor), "Covering foreground hides trim");
        foreach (var host in new[] { "StartMenuExperienceHost", "SearchHost", "SearchApp", "SearchUI", "ShellExperienceHost", "shellhost" })
        {
            Check(TaskbarTrim.Visible(bar, monitor, work, monitor, TaskbarTrim.MenuHost(host)),
                "Keep lace during a monitor-sized shell transition for " + host);
        }
        Check(!TaskbarTrim.MenuHost("explorer") && !TaskbarTrim.MenuHost("Game") &&
            !TaskbarTrim.MenuHost("MySearchHost"), "Only actual shell menus qualify as menu hosts");
        var topBar = new Rect(-1920, -1080, 1920, 72);
        foreach (double scale in new[] { 1, 1.25, 4d / 3, 1.5, 2 })
        {
            double reserve = Math.Ceiling(32 * scale);
            Check(TaskbarTrim.SurfaceBounds(bar, scale, 0, true) ==
                new Rect(bar.Left, bar.Top - reserve, bar.Width, bar.Height + reserve),
                "The bottom tray reserves whole pixels above its inner edge");
            Check(TaskbarTrim.SurfaceBounds(topBar, scale, 2, true) ==
                new Rect(topBar.Left, topBar.Top, topBar.Width, topBar.Height + reserve),
                "The top tray expands downwards on a secondary display");
            Check(TaskbarTrim.SurfaceBounds(bar, scale, 0, false) == bar &&
                TaskbarTrim.SurfaceBounds(topBar, scale, 2, false) == topBar, "Icons-only needs no extra surface");
        }
        var vertical = new Rect(-1920, 0, 72, 1080);
        Check(TaskbarTrim.SurfaceBounds(vertical, 1.5, 1, true) == vertical &&
            TaskbarTrim.SurfaceBounds(vertical, 1.5, 3, true) == vertical, "Side trays stay within their bounds");
        Check(!TaskbarTrim.Visible(bar, monitor, work, monitor, TaskbarTrim.MenuHost("explorer")),
            "A fullscreen Explorer window is not Start");
        Check(!TaskbarTrim.Visible(bar, monitor, monitor, monitor, true), "Start does not override auto-hide");
        var trimHandle = new IntPtr(1);
        var trayHandle = new IntPtr(2);
        var startHandle = new IntPtr(3);
        var other = new IntPtr(4);
        IntPtr Previous(IntPtr handle, uint command)
        {
            Check(command == 3, "Inspect only windows above the trim");
            return handle == trimHandle ? other : handle == other ? startHandle : IntPtr.Zero;
        }
        Check(TaskbarTrim.Covered(trimHandle, trayHandle, startHandle, Previous), "Start host above the lace");
        Check(TaskbarTrim.Covered(trimHandle, trayHandle, IntPtr.Zero, (_, __) => trayHandle), "Raised tray after a click");
        Check(!TaskbarTrim.Covered(trimHandle, trayHandle, IntPtr.Zero, Previous), "Leave other foreground apps alone");
        var order = new TaskbarTrim.OrderCheck();
        Check(order.Due(0, true, out bool force) && force &&
            !order.Due(40, false, out _) && order.Due(100, false, out force) && !force &&
            order.Due(300, false, out force) && !force && order.Due(340, false, out force) && force &&
            !order.Due(380, false, out _) && order.Due(700, false, out force) && !force,
            "Raise once at focus change and once after Start animates, then only if covered");
        Check(order.Due(720, true, out force) && force && order.Due(760, true, out force) && force &&
            order.Due(1040, false, out force) && !force && order.Due(1080, false, out force) && force,
            "The newest Start transition replaces the previous deadline");
        var cadence = new TaskbarTrim.Cadence();
        Check(cadence.Due(0, true, false) == TaskbarTrim.Check.Layout &&
            cadence.Due(32, false, false) == TaskbarTrim.Check.Idle &&
            cadence.Due(100, false, false) == TaskbarTrim.Check.Order,
            "Check z-order independent of icons without rebuilding the layer");
        foreach (long time in new long[] { 200, 320, 420 })
            Check(cadence.Due(time, true, false) == TaskbarTrim.Check.Layout,
                "React to each Start open/close before the regular refresh");
        Check(cadence.Due(450, false, true) == TaskbarTrim.Check.Layout, "Consume a fresh button snapshot immediately");
        int layouts = 0, orderChecks = 0;
        for (long time = 550; time <= 6450; time += 100)
        {
            var due = cadence.Due(time, false, false);
            if (due == TaskbarTrim.Check.Layout) layouts++;
            if (due == TaskbarTrim.Check.Order) orderChecks++;
        }
        Check(layouts == 12 && orderChecks == 48, "Keep tracking during a six-second drag with only two layout checks per second");
        Check(!TaskbarTrim.Visible(bar, monitor, monitor, work), "Auto-hide does not reserve taskbar space");
        Check(TaskbarTrim.Visible(new Rect(-1920, 0, 72, 1080), monitor,
            new Rect(-1848, 0, 1848, 1080), Rect.Empty), "Left-docked taskbar");
        var free = Rect.Empty;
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
        Check(slots[0].Icon == new Rect(488, 10, 28, 28) && slots[1].Icon == new Rect(688, 10, 28, 28),
            "Icon centers and running indicators at 150%");
        var transition = new TaskbarTrim.ButtonInfo(buttons[0].Bounds, app, "Appid: MSEdge.UserData.Profile1");
        var partial = new[] { buttons[0], transition };
        Check(transition.Role == "edge" && !TaskbarTrim.Ready(partial, TaskbarTrim.Slots(bar, 1.5, partial)) &&
            !TaskbarTrim.Ready(Array.Empty<TaskbarTrim.ButtonInfo>(), slots) &&
            !TaskbarTrim.Ready(new[] { new TaskbarTrim.ButtonInfo(buttons[0].Bounds, app) }, slots) &&
            TaskbarTrim.Ready(buttons, slots), "Do not replace a good snapshot with an incomplete UIA result");
        const string storage = @"X:\Test\KittyApp\Icons";
        var native = new HashSet<string>();
        foreach (string role in new[] { "explorer", "vscode", "chrome", "steam", "telegram", "discord" })
        {
            string path = Path.Combine(storage, Palette.All[0].Key, role + ".ico,0");
            Check(TaskbarTrim.NativeRole(path, storage) == role && TaskbarTrim.NativeRole(path, @"X:\Other") == null,
                "Only skip actual KittyApp icon locations");
            native.Add(role);
            string id = role == "vscode" ? "Appid: Microsoft.VisualStudioCode" : role;
            Check(new TaskbarTrim.ButtonInfo(buttons[0].Bounds, app, id).Role == role &&
                new TaskbarTrim.ButtonInfo(buttons[0].Bounds, app, id, native).Native, "Keep native " + role);
        }
        var profiles = new[] {
            new TaskbarTrim.ButtonInfo(buttons[0].Bounds, app, "Appid: Chrome", native),
            new TaskbarTrim.ButtonInfo(buttons[3].Bounds, app, "Appid: Chrome.UserData.Profile1", native)
        };
        var browsers = TaskbarTrim.Slots(bar, 1.5, profiles);
        Check(browsers[0].Role == null && browsers[1].Role == "chrome",
            "A themed Chrome pin must not suppress the other profile");
        profiles[1] = new TaskbarTrim.ButtonInfo(buttons[3].Bounds, app, "Appid: Chrome", native);
        var both = TaskbarTrim.Slots(bar, 1.5, profiles);
        Check(both[0].Role == "chrome" && both[1].Role == "chrome", "Do not blindly exclude multiple windows");
        Check(TaskbarTrim.Incomplete(both, browsers) && TaskbarTrim.Incomplete(both, new[] { both[0] }) &&
            !TaskbarTrim.Incomplete(both, both) && !TaskbarTrim.Incomplete(both, slots),
            "Retry an incomplete row once without delaying an app change");
        var trim = TaskbarTrim.Draw(Palette.All[0], 1280, 48, free, false, slots);
        Check(trim.IsFrozen && trim.Width == 1280 && trim.Height == 48, "Trim without app button ribbons");
        var apps = new[] {
            new TaskbarTrim.ButtonInfo(buttons[0].Bounds, app, "Appid: Spotify", native),
            new TaskbarTrim.ButtonInfo(new Rect(-1050, 1008, 66, 72), app, "Appid: Chrome", native),
            buttons[3]
        };
        slots = TaskbarTrim.Slots(bar, 1.5, apps);
        var icons = TaskbarTrim.Draw(Palette.All[0], 1280, 48, free, slots: slots, replaceIcons: true, lace: false);
        const int extra = 32;
        var pixels = new byte[1280 * (48 + extra) * 4];
        void RenderTrim(DrawingImage artwork, int height = 48)
        {
            Check(artwork.Width == 1280 && artwork.Height == height, "Trim raster must use the exact surface size");
            var test = new DrawingVisual();
            using (var dc = test.RenderOpen()) dc.DrawImage(artwork, new Rect(0, 0, 1280, height));
            var bitmap = new RenderTargetBitmap(1280, height, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(test);
            bitmap.CopyPixels(pixels, 1280 * 4, 0);
        }
        byte Alpha(int x, int y) => pixels[(y * 1280 + x) * 4 + 3];
        RenderTrim(trim);
        Check(Alpha(502, 24) < 40 && Alpha(702, 24) < 40, "Lace alone never replaces app icons");
        RenderTrim(icons);
        for (int y = 12; y < 36; y++)
            for (int x = 490; x < 514; x++)
                if (Math.Pow(x + .5 - 502, 2) + Math.Pow(y + .5 - 24, 2) < 11.5 * 11.5)
                    Check(Alpha(x, y) >= 250, "Round artwork covers a 24-DIP native disc");
        Check(Alpha(488, 10) == 0 && Alpha(489, 36) == 0, "No colored plate behind transparent corners");
        for (int y = 0; y < 48; y++)
            for (int x = 580; x < 724; x++)
                Check(Alpha(x, y) == 0, "No overlays or bows on native pins or unknown programs");
        Check(Alpha(502, 45) == 0 && Alpha(569, 24) == 0 && Alpha(30, 2) == 0, "Icons-only leaves tray, indicators and lace clear");
        // The menu can cover the tray before a foreground event arrives. The
        // desktop edge must already be complete, even without the button list.
        var edgeSpace = TaskbarTrim.EdgeSpace(1280, 48);
        Check(!edgeSpace.IsEmpty && edgeSpace.Left >= 0 && edgeSpace.Right <= 1280,
            "The permanent mascot fits the screen independently of the button gap");
        int kittyX = (int)(edgeSpace.Left + edgeSpace.Width / 2);
        foreach (bool top in new[] { false, true })
        {
            int trayY = top ? 0 : extra, stripY = top ? 48 : 0;
            int seam = top ? 48 : extra, direction = top ? 1 : -1;
            RenderTrim(TaskbarTrim.Draw(Palette.All[0], 1280, 48, free, top, slots, true, extra: extra), 48 + extra);
            Check(Alpha(kittyX, seam + direction * 15) >= 250, "Kitty is already visible outside the tray");
            bool lace = false;
            for (int y = 0; y < 6; y++)
                for (int x = 20; x < 56; x++)
                    lace |= Alpha(x, seam + (top ? y : -1 - y)) > 100;
            Check(lace, "Lace remains visible on the work-area side of the covered tray");
            Check(Alpha(502, trayY + 24) >= 250, "The app icon stays aligned inside the tray");
            Check(Alpha(30, trayY + 24) > 0, "Keep the faint tray tint");
            for (int y = trayY; y < trayY + 48; y++)
                for (int x = 0; x < 1280; x++)
                    if (x < 488 || x >= 516)
                        Check(Alpha(x, y) <= 40, "Only tint outside icon slots, no second mascot or lace");

            var reference = (byte[])pixels.Clone();
            void SameEdge(DrawingImage artwork)
            {
                RenderTrim(artwork, 48 + extra);
                for (int i = stripY * 1280 * 4; i < (stripY + extra) * 1280 * 4; i++)
                    Check(pixels[i] == reference[i], "The entire edge must remain pixel-identical across shell transitions");
            }
            SameEdge(TaskbarTrim.Draw(Palette.All[0], 1280, 48, free, top, extra: extra));
            Check(Alpha(502, trayY + 24) <= 40, "Removing icons only changes the tray");
            SameEdge(TaskbarTrim.Draw(Palette.All[0], 1280, 48, Rect.Empty, top, slots, true, extra: extra));
            SameEdge(TaskbarTrim.Draw(Palette.All[0], 1280, 48, Rect.Empty, top, extra: extra));

            RenderTrim(TaskbarTrim.Draw(Palette.All[0], 1280, 48, free, top, slots, true, lace: false, extra: extra), 48 + extra);
            Check(Alpha(502, trayY + 24) >= 250, "Icons-only keeps the icon in its native slot");
            for (int y = stripY; y < stripY + extra; y++)
                for (int x = 0; x < 1280; x++)
                    Check(Alpha(x, y) == 0, "The reserve stays transparent when lace is disabled");
        }
        var drag = new TaskbarTrim.DragState();
        drag.Sample(new Point(310, 1050), true, 0);
        drag.Sample(new Point(319, 1050), true, 45);
        drag.Sample(new Point(330, 1050), true, 80);
        Check(!drag.Moving, "A click doesn't hide icons");
        drag.Sample(new Point(330, 1050), true, 140);
        drag.Sample(new Point(310, 1050), true, 160);
        Check(drag.Moving, "Hide swapped icons until drag ends");
        drag.Sample(new Point(310, 1050), false, 200);
        Check(!drag.Pressed && !drag.Moving, "Resume after drop");
        var original = Catalog.Collections.Single(c => c.Id == "kitty-v1").Variants;
        var visual = new DrawingVisual();
        using (var dc = visual.RenderOpen())
        {
            for (int i = 0; i < original.Length; ++i)
            {
                var row = new Rect(0, i * 48, 660, 48);
                var art = TaskbarTrim.Preview(original[i], replaceIcons: true);
                Check(art.IsFrozen && art.Width == row.Width && art.Height == row.Height, "Trim preview bounds");
                dc.DrawRectangle(i % 2 == 0 ? Ink.Color("#FFF6FB") : Ink.Color("#242432"), null, row);
                dc.DrawImage(art, row);
            }
        }
        Png(visual, "artifacts/TaskbarTrim.png", 660, original.Length * 48);
        Console.WriteLine("OK    Taskbar: six previews, native pins, incomplete snapshots, no plates, DPI, drag and tray.");
    }
}
