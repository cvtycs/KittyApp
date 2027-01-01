using System;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using BowCursor;
using Screen = System.Windows.Forms.Screen;

static partial class Checks
{
    // Test windows only. Do not change the default monitor or window
    // activation policy of the installed application.
    static Screen TestDisplay()
    {
        string requested = Environment.GetEnvironmentVariable("KITTYAPP_TEST_DISPLAY");
        if (!string.IsNullOrEmpty(requested))
        {
            var match = Screen.AllScreens.FirstOrDefault(s =>
                string.Equals(s.DeviceName, requested, StringComparison.OrdinalIgnoreCase));
            if (match == null || match.Primary)
                throw new InvalidOperationException("The selected secondary test display is unavailable.");
            return match;
        }
        return Screen.AllScreens.FirstOrDefault(s => !s.Primary) ?? Screen.PrimaryScreen;
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern int SetWindowLong(IntPtr hwnd, int index, int flags);

    static void CheckTestDisplay()
    {
        var screen = TestDisplay();
        Console.WriteLine("Test display: " + screen.DeviceName + " " + screen.WorkingArea);
        // Verify HWND placement without ever making the test window visible.
        var probe = new Window { Width = 1000, Height = 728 };
        PrepareTestWindow(probe);
        try
        {
            var handle = new WindowInteropHelper(probe).EnsureHandle();
            Check(!IsWindowVisible(handle) && !probe.IsActive && !probe.ShowActivated &&
                Screen.FromHandle(handle).DeviceName == screen.DeviceName, "Passive window placement");
            Check(GetWindowRect(handle, out var r), "Read hidden probe location");
            Console.WriteLine("OK    Hidden, non-activating window at " + r.Left + ", " + r.Top);
        }
        finally { probe.Close(); }
        CheckOverlaySizing();
    }

    static void CheckUpdateDisplay(Window hub)
    {
        var display = TestDisplay();
        var args = UpdateDisplay.Arguments(hub).Split(' ');
        Check(args.Length == 2 && args[1] == display.DeviceName && UpdateDisplay.Arguments(null) == "",
            "Only an interactive update should carry a monitor");
        var replacement = new Window { Width = 900, Height = 620, ShowInTaskbar = false };
        var popup = new Window { Width = 394, Height = 132, ShowInTaskbar = false };
        try
        {
            replacement.WindowStartupLocation = WindowStartupLocation.CenterScreen;
            UpdateDisplay.Restore(replacement, new[] { args[0], "not-a-display" });
            Check(replacement.WindowStartupLocation == WindowStartupLocation.CenterScreen,
                "A disconnected monitor must not leave the hub offscreen");
            UpdateDisplay.Restore(replacement, args);
            UpdateDisplay.Notice(popup, hub);
            foreach (var window in new[] { replacement, popup })
            {
                var handle = new WindowInteropHelper(window).EnsureHandle();
                Check(!window.ShowActivated && !window.IsActive && !IsWindowVisible(handle) &&
                    Screen.FromHandle(handle).DeviceName == display.DeviceName,
                    "Keep the notification and new hub on the same display without activating them");
                var area = display.WorkingArea;
                Check(GetWindowRect(handle, out var r) && r.Left >= area.Left - 1 && r.Top >= area.Top - 1 &&
                    r.Right <= area.Right + 1 && r.Bottom <= area.Bottom + 1, "Keep update windows inside the work area");
            }
        }
        finally { popup.Close(); replacement.Close(); }
        Console.WriteLine("OK    Update windows: same display, no activation, disconnected display fallback.");
    }

    static void CheckOverlaySizing()
    {
        var area = TestDisplay().WorkingArea;
        var probe = new Window();
        Companion.Configure(probe, true);
        PrepareTestWindow(probe);
        try
        {
            var handle = new WindowInteropHelper(probe).EnsureHandle();
            int width = System.Windows.Forms.SystemInformation.MaxWindowTrackSize.Width + 128;
            int x = area.Left + 24, y = area.Top + 24;
            Check(SetWindowPos(handle, IntPtr.Zero, x, y, width, 80, 4 | 16), "Try standard overlay resize");
            Check(GetWindowRect(handle, out var initial), "Read standard resize bounds");
            TaskbarTrim.FitSurface(handle, new Rect(x, y, width, 80));
            ProcessUi();
            Check(!IsWindowVisible(handle) && !probe.IsActive && GetWindowRect(handle, out var r) &&
                r.Left == x && r.Top == y && r.Right - r.Left == width && r.Bottom - r.Top == 80,
                "Restore physical bounds after a display size transition");
            Console.WriteLine("OK    Hidden overlay width after resolution change: " +
                (initial.Right - initial.Left) + " to " + width + ".");
        }
        finally { probe.Close(); }
    }

    static void PrepareTestWindow(Window window)
    {
        var display = TestDisplay();
        var area = display.WorkingArea;
        var dpi = VisualTreeHelper.GetDpi(window);
        window.ShowActivated = window.ShowInTaskbar = window.Topmost = false;
        window.Opacity = 0;
        window.WindowStartupLocation = WindowStartupLocation.Manual;
        window.Left = (area.Left + 24) / dpi.DpiScaleX;
        window.Top = (area.Top + 24) / dpi.DpiScaleY;
        // A simulated button press can call Focus() even on a transparent
        // window. Suppress both WPF focus and native click activation.
        Keyboard.AddPreviewGotKeyboardFocusHandler(window, (_, e) => e.Handled = true);
        window.SourceInitialized += (_, __) =>
        {
            var handle = new WindowInteropHelper(window).Handle;
            const int extended = -20, passive = 0x08000000 | 0x80 | 0x20;
            SetWindowLong(handle, extended, GetWindowLong(handle, extended) | passive);
            Check((GetWindowLong(handle, extended) & passive) == passive, "Test window must not activate");
            if (!display.Primary)
            {
                const int noSize = 1, noZOrder = 4, noActivate = 16;
                Check(SetWindowPos(handle, IntPtr.Zero, area.Left + 24, area.Top + 24, 0, 0,
                    noSize | noZOrder | noActivate), "Position window on secondary test display");
                Check(Screen.FromHandle(handle).DeviceName == display.DeviceName, "Unexpected test display");
            }
        };
    }
}
