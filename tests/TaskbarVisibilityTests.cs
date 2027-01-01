using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Interop;
using BowCursor;

static partial class Checks
{
    static void TaskbarVisibilityTests()
    {
        var video = new IntPtr(100);
        var other = new IntPtr(101);
        var host = new IntPtr(102);
        var popup = new IntPtr(103);
        var screen = new Rect(-2560, -360, 2560, 1440);
        var neighbor = new Rect(0, 0, 1920, 1080);
        var bar = new Rect(-2560, 1008, 2560, 72);
        var work = new Rect(-2560, -360, 2560, 1368);
        var tray = new TaskbarTrim.Tray(new IntPtr(1), bar, screen, work, 1.5);
        var owner = tray.Handle;
        var bounds = screen;
        int reads = 0, hosts = 0, hits = 0;
        var coverage = new TaskbarTrim.Coverage(
            (x, y) => { Check(screen.Contains(x, y), "Probe inside the physical display"); ++hits; return owner; },
            h => { reads++; return bounds; }, h => { hosts++; return h == host; });
        bool Full(IntPtr active, Rect frame)
        {
            coverage.Clear();
            return coverage.Fullscreen(tray, active, frame);
        }

        Check(!Full(other, neighbor) && !coverage.Changed() && reads == 0 && hosts == 0 && hits == 2,
            "The normal tray path needs one hit test and no process lookups");
        owner = video;
        Check(coverage.Changed() && Full(other, neighbor) && !coverage.Changed(),
            "Cold start with an inactive player and focus on a different fullscreen app");
        Check(Full(IntPtr.Zero, Rect.Empty) && Full(host, Rect.Empty) && Full(other, Rect.Empty),
            "No foreground, Start/Search and focus transfer cannot draw over the player");
        Check(Full(video, bounds), "Active fullscreen player");
        owner = tray.Handle;
        Check(coverage.Changed() && !Full(other, neighbor), "The tray has returned above the old player");
        Check(Full(video, bounds), "A fullscreen foreground wins while the taskbar animates away");
        owner = host;
        Check(!Full(other, neighbor) && !Full(host, Rect.Empty), "A monitor-size shell surface isn't a player");
        owner = video;
        foreach (var r in new[] { work, Rect.Empty, neighbor, Rect.Inflate(screen, -2, -2),
            new Rect(screen.X, screen.Bottom - 600, screen.Width, 600) })
        {
            bounds = r;
            Check(!Full(other, neighbor), "Ignore maximized, minimized, hidden or partial surfaces " + r);
        }
        foreach (var r in new[] { Rect.Inflate(screen, -1, -1), screen, Rect.Union(screen, neighbor) })
        {
            bounds = r;
            Check(Full(other, neighbor), "Physical DPI rounding and spanning fullscreen windows " + r);
        }
        Check(!TaskbarTrim.Fills(screen, Rect.Empty, work) && !TaskbarTrim.Fills(screen, new Rect(), work),
            "No coverage without a monitor");
        var maximized = new Rect(screen.X, screen.Y, screen.Width, screen.Height - 1);
        Check(TaskbarTrim.Visible(bar, screen, maximized, maximized, revealed: true),
            "One-pixel auto-hide reservation does not turn a maximized app into fullscreen");
        var playback = new TaskbarTrim.Coverage((x, y) => bar.Contains(x, y) ? popup : video,
            h => h == video ? screen : bar, h => false);
        Check(playback.Fullscreen(tray, popup, bar), "A separate media control can cover the entire taskbar");

        foreach (var strip in new[] {
            bar, new Rect(screen.Left, screen.Top, screen.Width, 72),
            new Rect(screen.Left, screen.Top, 72, screen.Height), new Rect(-72, screen.Top, 72, screen.Height)
        })
        {
            var edge = new TaskbarTrim.Tray(tray.Handle, strip, screen, work, 1.5);
            bool playing = true;
            var test = new TaskbarTrim.Coverage((x, y) =>
            {
                Check(screen.Contains(x, y), "Fallback hit inside the display");
                double t = strip.Height > strip.Width ? (y - strip.Top) / strip.Height : (x - strip.Left) / strip.Width;
                return t < .3 ? IntPtr.Zero : t < .6 ? popup : playing ? video : tray.Handle;
            }, h => h == video ? screen : strip, h => false);
            Check(test.Fullscreen(edge, other, neighbor), "A tooltip and a missing hit cannot mask the player");
            playing = false;
            Check(test.Changed(), "Player left under a stationary tooltip");
            test.Clear();
            Check(!test.Changed() && !test.Fullscreen(edge, other, neighbor), "Discard obsolete display probes");
        }

        coverage.Clear();
        int before = hits;
        foreach (var invalid in new[] { Rect.Empty, neighbor, new Rect(0, 0, 1, 200) })
            Check(!coverage.Fullscreen(new TaskbarTrim.Tray(tray.Handle, invalid, screen, work, 1), other, neighbor),
                "Don't probe a collapsed or disconnected taskbar");
        Check(hits == before && !coverage.Changed(), "No invalid screen reads");
        Console.WriteLine("OK    Per-monitor fullscreen, shell handoff, DPI, vertical trays, popups and fast path.");
    }

    static void TaskbarFullscreenRecoveryTests()
    {
        var left = TestTray(1);
        var right = TestTray(2, 72, 1.5);
        var palette = Palette.All.Single(p => p.Key == "vesper-v1-silver");
        var movie = new IntPtr(8801);
        var game = new IntPtr(8802);
        var surfaces = new List<Window>();
        bool playing = true, gaming = false, attached = true;
        var coverage = new TaskbarTrim.Coverage((x, y) => left.Bar.Contains(x, y)
            ? (playing ? movie : left.Handle) : (gaming ? game : right.Handle),
            h => h == movie ? left.Monitor : right.Monitor, _ => false);
        Window Create() { var w = new Window { Opacity = 0 }; surfaces.Add(w); return w; }
        using (var trim = new TaskbarTrim(() => attached ? new[] { left, right } : new[] { right },
            Create, coverage: coverage))
        {
            bool Shown(int i) => surfaces[i].IsVisible &&
                IsWindowVisible(new WindowInteropHelper(surfaces[i]).Handle);
            trim.Update(palette);
            Check(surfaces.Count == 1 && Shown(0) && trim.State == TrimState.Visible,
                "Sign-in while one display is already fullscreen");
            playing = false;
            trim.Update(palette);
            Check(surfaces.Count == 2 && Shown(0) && Shown(1), "Restore the tray that was missing at sign-in");
            for (int i = 0; i < 300; ++i)
            {
                playing = (i & 1) != 0;
                gaming = (i & 2) != 0;
                if (i % 7 == 0) trim.ShellChanged();
                trim.Update(palette);
                Check(Shown(0) != gaming && Shown(1) != playing &&
                    trim.State == (gaming && playing ? TrimState.Fullscreen : TrimState.Visible),
                    "Independently hide and restore each monitor through Explorer changes");
            }
            Check(surfaces.Count == 2 && surfaces.All(w => !w.IsActive), "Reuse both passive taskbar windows");
            var old = new WindowInteropHelper(surfaces[1]).Handle;
            attached = false;
            gaming = false;
            trim.Update(palette);
            Check(Shown(0) && !IsWindow(old) && !coverage.Changed(), "Disconnect the covered display");
            left = TestTray(3, 60, 1.25);
            attached = true;
            trim.ShellChanged();
            trim.Update(palette);
            Check(surfaces.Count == 2 && Shown(0), "Reconnected screen still has a movie");
            playing = false;
            trim.Update(palette);
            Check(surfaces.Count == 3 && Shown(2) && Shown(0), "Restore at the new DPI after the player closes");
            var handle = new WindowInteropHelper(surfaces[2]).Handle;
            var expected = TaskbarTrim.SurfaceBounds(left.Bar, left.Scale, 0, true);
            Check(GetWindowRect(handle, out var r) && new Rect(r.Left, r.Top, r.Right - r.Left, r.Bottom - r.Top) == expected,
                "No old surface coordinates after reconnect");
            trim.Update(null);
            Check(surfaces.All(w => !w.IsVisible) && !coverage.Changed(), "Release layers and samples on opt-out");
        }
        Console.WriteLine("OK    300 two-display fullscreen changes with passive native windows and repeated shell recovery.");
    }
}
