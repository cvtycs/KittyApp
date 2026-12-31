using System;
using System.Runtime.InteropServices;
using System.Windows.Interop;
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
        bool queued, focusChanged, shellChanged;

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern int RegisterWindowMessage(string name);
        int taskbarCreated;

        IntPtr OnShellMessage(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            const int displayChange = 0x7e, powerBroadcast = 0x218, resumeAutomatic = 18;
            // Coalesce bursts and inspect the new layout on the next
            // dispatcher tick, never while handling a shell broadcast.
            if ((taskbarCreated != 0 && message == taskbarCreated) || message == displayChange ||
                (message == powerBroadcast && wParam == new IntPtr(resumeAutomatic))) shellChanged = true;
            return IntPtr.Zero;
        }

        void StartWatching()
        {
            // Even a taskbar-only companion needs a top-level receiver before
            // Explorer is ready. Periodic discovery also covers missed events.
            try
            {
                taskbarCreated = RegisterWindowMessage("TaskbarCreated");
                HwndSource.FromHwnd(new WindowInteropHelper(this).EnsureHandle())?.AddHook(OnShellMessage);
            }
            catch (Exception ex) when (Transient(ex)) { }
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
