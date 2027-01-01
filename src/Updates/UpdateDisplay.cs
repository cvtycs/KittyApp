using System;
using System.Linq;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using Screen = System.Windows.Forms.Screen;

namespace BowCursor
{
    // Only the interactive update handoff carries a display name. No saved
    // coordinates, and no change to normal launches or the daily check.
    internal static class UpdateDisplay
    {
        const string Reopen = "--reopen-on";

        static Screen Display(Window owner)
        {
            if (owner == null || !owner.IsLoaded) return null;
            var handle = new WindowInteropHelper(owner).Handle;
            return handle == IntPtr.Zero ? null : Screen.FromHandle(handle);
        }

        internal static string Arguments(Window owner)
        {
            var screen = Display(owner);
            return screen == null ? "" : Reopen + " " + screen.DeviceName;
        }

        internal static void Restore(Window window, string[] args)
        {
            if (args.Length != 2 || args[0] != Reopen) return;
            var screen = Screen.AllScreens.FirstOrDefault(s =>
                string.Equals(s.DeviceName, args[1], StringComparison.OrdinalIgnoreCase));
            if (screen != null) Place(window, screen, false);
        }

        internal static void Notice(Window popup, Window owner)
        {
            var screen = Display(owner);
            if (screen != null) Place(popup, screen, true);
        }

        static void Place(Window window, Screen screen, bool corner)
        {
            window.ShowActivated = false;
            window.WindowStartupLocation = WindowStartupLocation.Manual;
            void Position()
            {
                var dpi = VisualTreeHelper.GetDpi(window);
                var work = screen.WorkingArea;
                double width = work.Width / dpi.DpiScaleX, height = work.Height / dpi.DpiScaleY;
                if (!corner)
                {
                    window.MinWidth = Math.Min(window.MinWidth, width);
                    window.MinHeight = Math.Min(window.MinHeight, height);
                    window.Width = Math.Min(window.Width, width);
                    window.Height = Math.Min(window.Height, height);
                }
                double dx = width - window.Width, dy = height - window.Height;
                window.Left = work.Left / dpi.DpiScaleX + Math.Max(0, corner ? dx - 18 : dx / 2);
                window.Top = work.Top / dpi.DpiScaleY + Math.Max(0, corner ? dy - 18 : dy / 2);
            }
            Position();
            // The target monitor may use a different DPI from the one WPF
            // reported before the native window existed.
            window.SourceInitialized += (_, __) => Position();
        }
    }
}
