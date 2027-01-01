using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows;

namespace BowCursor
{
    internal sealed partial class TaskbarTrim
    {
        [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(CursorPoint point);
        [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr window, uint flags);
        [DllImport("user32.dll")] static extern bool IsIconic(IntPtr hwnd);

        internal static IntPtr WindowAt(int x, int y)
        {
            const uint root = 2;
            return GetAncestor(WindowFromPoint(new CursorPoint { X = x, Y = y }), root);
        }

        // DWM and Explorer can round opposite edges differently at fractional DPI.
        internal static bool Fills(Rect frame, Rect display, Rect work) =>
            !frame.IsEmpty && !display.IsEmpty && display.Width > 1 && display.Height > 1 &&
            (frame != work || work == display) &&
            frame.Left <= display.Left + 1 && frame.Top <= display.Top + 1 &&
            frame.Right >= display.Right - 1 && frame.Bottom >= display.Bottom - 1;

        // A player can keep covering one screen after the user activates another.
        // Look through our click-through layer at the actual taskbar on each
        // display. Never infer coverage from a fullscreen window behind the tray.
        internal sealed class Coverage
        {
            readonly Func<int, int, IntPtr> hit;
            readonly Func<IntPtr, Rect> bounds;
            readonly Func<IntPtr, bool?> isShell;
            readonly List<(int X, int Y, IntPtr Owner)> points = new List<(int, int, IntPtr)>();

            internal Coverage(Func<int, int, IntPtr> hit = null, Func<IntPtr, Rect> bounds = null,
                Func<IntPtr, bool?> isShell = null)
            {
                this.hit = hit ?? WindowAt;
                this.bounds = bounds ?? Front;
                this.isShell = isShell ?? IsShell;
            }

            internal void Clear() => points.Clear();

            // Also notice entering/exiting fullscreen without a focus change.
            // No process lookup or window enumeration on the fast path.
            internal bool Changed()
            {
                foreach (var p in points)
                    if (hit(p.X, p.Y) != p.Owner) return true;
                return false;
            }

            IntPtr Sample(Rect bar, double along)
            {
                bool horizontal = bar.Width >= bar.Height;
                int x = (int)Math.Floor(bar.Left + bar.Width * (horizontal ? along : .5));
                int y = (int)Math.Floor(bar.Top + bar.Height * (horizontal ? .5 : along));
                var owner = hit(x, y);
                points.Add((x, y, owner));
                return owner;
            }

            internal bool Fullscreen(Tray tray, IntPtr foreground, Rect front)
            {
                var bar = tray.Bar;
                if (!OnDisplay(bar, tray.Monitor)) return false;
                var center = Sample(bar, .5);
                if (Fills(front, tray.Monitor, tray.Work)) return true;
                if (center == tray.Handle) return false;

                // The caller already classified the foreground (including
                // Start/Search). A shell menu on another screen doesn't exempt
                // a player here. A small popup can obscure the center point.
                bool Covers(IntPtr owner) => owner != IntPtr.Zero && owner != tray.Handle &&
                    owner != foreground && Fills(bounds(owner), tray.Monitor, tray.Work) && isShell(owner) != true;
                if (Covers(center)) return true;
                var first = Sample(bar, .2);
                if (first != center && Covers(first)) return true;
                var last = Sample(bar, .8);
                if (last != first && last != center && Covers(last)) return true;
                if (first == tray.Handle || last == tray.Handle) return false;

                // Some players put a separate, full-width playback control
                // over the entire bottom strip. Check the center of that same
                // display only when the tray is absent at all three points.
                var inside = Sample(tray.Monitor, .5);
                return inside != center && inside != first && inside != last && Covers(inside);
            }
        }
    }
}
