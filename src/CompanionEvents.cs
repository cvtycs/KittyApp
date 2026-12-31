using System;
using System.Runtime.InteropServices;
using System.Windows.Threading;

namespace BowCursor
{
    internal sealed partial class Companion
    {
        const uint ForegroundEvent = 3, LocationEvent = 0x800B, SkipOwnProcess = 2;
        delegate void WindowEvent(IntPtr hook, uint type, IntPtr hwnd, int objectId, int childId, uint thread, uint time);

        [DllImport("user32.dll")]
        static extern IntPtr SetWinEventHook(uint first, uint last, IntPtr module, WindowEvent callback,
            uint process, uint thread, uint flags);
        [DllImport("user32.dll")] static extern bool UnhookWinEvent(IntPtr hook);

        // Out-of-context events arrive on our dispatcher thread. Subscribe to
        // location changes only on the active decorated window's UI thread.
        WindowEvent windowEvent;
        IntPtr focusHook, locationHook, tracked;
        bool queued, focusChanged;

        void StartWatching()
        {
            windowEvent = OnWindowEvent;
            focusHook = SetWinEventHook(ForegroundEvent, ForegroundEvent, IntPtr.Zero,
                windowEvent, 0, 0, SkipOwnProcess);
        }

        void TrackWindow(IntPtr hwnd)
        {
            if (hwnd == tracked) return;
            if (locationHook != IntPtr.Zero) UnhookWinEvent(locationHook);
            tracked = hwnd;
            locationHook = IntPtr.Zero;
            if (hwnd == IntPtr.Zero) return;
            uint thread = GetWindowThreadProcessId(hwnd, out int process);
            if (thread != 0 && process != 0)
                locationHook = SetWinEventHook(LocationEvent, LocationEvent, IntPtr.Zero,
                    windowEvent, (uint)process, thread, SkipOwnProcess);
        }

        void StopWatching()
        {
            TrackWindow(IntPtr.Zero);
            if (focusHook != IntPtr.Zero) UnhookWinEvent(focusHook);
            focusHook = IntPtr.Zero;
        }

        internal static bool IsFrameEvent(IntPtr owner, IntPtr hwnd, int objectId, int childId) =>
            owner != IntPtr.Zero && hwnd == owner && objectId == 0 && childId == 0;

        void OnWindowEvent(IntPtr hook, uint type, IntPtr hwnd, int objectId, int childId, uint thread, uint time)
        {
            if (closed || Dispatcher.HasShutdownStarted) return;
            if (type == ForegroundEvent) focusChanged = true;
            else if (hook != locationHook || !IsFrameEvent(tracked, hwnd, objectId, childId)) return;
            if (queued) return;
            queued = true;
            Dispatcher.BeginInvoke(DispatcherPriority.Render, new Action(ProcessWindowEvent));
        }

        // Read the latest bounds once for a burst of events. No UI Automation,
        // shortcut reads or taskbar layout work on the hot path of a drag.
        void ProcessWindowEvent()
        {
            bool focus = focusChanged;
            queued = focusChanged = false;
            if (!closed && (focus || tracked != IntPtr.Zero)) Refresh(!focus);
        }
    }
}
