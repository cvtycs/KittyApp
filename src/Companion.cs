using System;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using System.Windows.Interop;

namespace BowCursor
{
    internal sealed partial class Companion
    {
        readonly Func<(Palette Color, Decorations Options, Palette Icons)> preference;
        readonly Action openHub, disable;
        readonly DispatcherTimer timer = new DispatcherTimer(DispatcherPriority.Background);
        readonly Stopwatch clock = Stopwatch.StartNew();
        readonly FrameMotion motion = new FrameMotion();
        FrameGuard guard;
        readonly Window[] edges = { new Window(), new Window(), new Window(), new Window() };
        readonly TaskbarTrim bar;
        readonly CompanionSession session;
        readonly ShellTiles tiles = new ShellTiles();
        readonly IntPtr[] frameHandles = new IntPtr[5];
        readonly Rect[] targets = new Rect[5], placed = new Rect[5];
        Palette current, iconColor;
        Decorations selection, app;
        IntPtr active, hidden;
        bool menu, closed;
        int corner;
        long nextPreferences, dismissMenu, retryAfter, retryFrame, retryBar, retryTiles;

        internal Companion(Func<(Palette Color, Decorations Options, Palette Icons)> readPreference, Action openHub,
            Action disable, CompanionSession session = null, TaskbarTrim taskbar = null)
        {
            this.session = session;
            bar = taskbar ?? new TaskbarTrim();
            preference = readPreference;
            this.openHub = openHub;
            this.disable = disable;
            Configure(this, false);
            foreach (var edge in edges) Configure(edge, true);
            Title = "KittyApp";
            timer.Interval = TimeSpan.FromMilliseconds(125);
            timer.Tick += (_, __) => Refresh();
            Closed += (_, __) =>
            {
                closed = true;
                timer.Stop();
                StopWatching();
                tiles.Dispose();
                bar.Dispose();
                foreach (var edge in edges) edge.Close();
            };
        }

        public void Start()
        {
            StartWatching();
            timer.Start();
            Refresh();
        }

        static void OpenFolder(Environment.SpecialFolder folder)
        {
            string path = Environment.GetFolderPath(folder);
            if (!Directory.Exists(path)) throw new IOException(Strings.FolderUnavailable);
            using (Process.Start(new ProcessStartInfo(path) { UseShellExecute = true })) { }
        }

        void Act(Action action)
        {
            menu = false;
            dismissMenu = 0;
            Content = null;
            try { action(); }
            catch (Exception ex) { MessageBox.Show(ex.Message, "KittyApp", MessageBoxButton.OK, MessageBoxImage.Warning); }
            if (!closed) Refresh();
        }

        internal static bool Transient(Exception ex) => ex is System.Runtime.InteropServices.ExternalException ||
            ex is IOException || ex is InvalidOperationException || ex is ArgumentException ||
            ex is UnauthorizedAccessException || ex is System.Security.SecurityException ||
            ex is TimeoutException || ex is System.Windows.Automation.ElementNotAvailableException;

        void Refresh(bool positionOnly = false)
        {
            if (clock.ElapsedMilliseconds < retryAfter) return;
            try { Follow(positionOnly); }
            catch (Exception ex) when (Transient(ex))
            {
                // A restarting Explorer or a display transition should not turn
                // off an enabled theme for the rest of the session.
                if (closed) return;
                HideOverlays();
                tiles.Reset();
                session?.Publish(TrimState.Retrying);
                TrackWindow(IntPtr.Zero);
                guard = default;
                active = IntPtr.Zero;
                app = Decorations.None;
                retryAfter = clock.ElapsedMilliseconds + 1000;
            }
            catch (Exception)
            {
                // Never leave an invisible input surface over the foreground app.
                if (!closed) Close();
            }
        }

        // A foreground handoff may report NULL for a tick. DWM can also
        // briefly stop reporting bounds while Explorer changes its layout.
        internal struct FrameGuard
        {
            IntPtr foreground, drawn;
            long nextLookup, focusUntil, boundsUntil;

            static bool InGrace(ref long until, long now)
            {
                if (until == 0) until = now + 140;
                return now < until;
            }

            public bool Resolve(IntPtr front, Decorations app, bool keepVisible, long now)
            {
                if (front == IntPtr.Zero && keepVisible && InGrace(ref focusUntil, now)) return false;
                focusUntil = 0;
                // A new shell window may not yet have a process or hosted child.
                // Retry a negative lookup, but never probe again during a drag.
                bool same = foreground == front;
                if (same && (front == IntPtr.Zero || app != Decorations.None || now < nextLookup)) return false;
                nextLookup = now + (same ? 1500 : 100);
                foreground = front;
                return true;
            }

            public bool KeepBounds(IntPtr hwnd, FrameStatus status, long now)
            {
                if (status == FrameStatus.Pending && hwnd == drawn && drawn != IntPtr.Zero &&
                    InGrace(ref boundsUntil, now)) return true;
                boundsUntil = 0;
                drawn = status == FrameStatus.Ready ? hwnd : IntPtr.Zero;
                return false;
            }
        }

        // Only the artwork is deferred during a resize. The actual frame
        // geometry keeps following the window, including during native drags.
        internal sealed class FrameMotion
        {
            Size painted, latest;
            double dpi;
            Palette color;
            long settled;

            public bool NeedsArt(Size size, double scale, Palette palette, long now)
            {
                if (latest != size)
                {
                    latest = size;
                    settled = now + 90;
                }
                if (color == palette && dpi == scale && (painted == size || now < settled)) return false;
                color = palette;
                dpi = scale;
                painted = size;
                return true;
            }
        }

        void HideOverlays()
        {
            if (IsVisible) Hide();
            foreach (var edge in edges)
                if (edge.IsVisible) edge.Hide();
            if (menu) Content = null;
            menu = false;
            dismissMenu = 0;
        }

        void ShowFrame(Rect frame, Rect work, double scale, long now)
        {
            if (motion.NeedsArt(frame.Size, scale, current, now))
            {
                var art = EdgeBrushes(current, frame, Edges(frame, scale), scale);
                for (int i = 0; i < edges.Length; i++)
                {
                    if (!(edges[i].Content is Border strip)) edges[i].Content = strip = new Border();
                    strip.Background = art[i];
                }
            }
            if (Content == null) Content = Panel(current, menu);
            ArrangeEdges(frame, scale, targets);
            targets[4] = Place(frame, work, scale, corner, menu);
            if (IsVisible && edges[0].IsVisible)
            {
                bool changed = false;
                for (int i = 0; i < targets.Length; i++) changed |= placed[i] != targets[i];
                if (!changed) return;
                if (PositionBatch(frameHandles, targets, placed))
                {
                    Array.Copy(targets, placed, placed.Length);
                    return;
                }
            }
            // First show, restored visibility, or a failed positioning batch.
            for (int i = 0; i < targets.Length; i++)
            {
                var layer = i < edges.Length ? edges[i] : this;
                MoveOverlay(layer, targets[i]);
                frameHandles[i] = new WindowInteropHelper(layer).Handle;
            }
            Array.Copy(targets, placed, placed.Length);
        }

        void Follow(bool positionOnly)
        {
            long now = clock.ElapsedMilliseconds;
            bool contrast = SystemParameters.HighContrast;
            bool manual = !positionOnly && session?.RefreshRequested == true;
            if (!positionOnly && (shellChanged || manual))
            {
                shellChanged = false;
                nextPreferences = retryBar = retryTiles = 0;
                if (manual) bar.Reset();
                else bar.ShellChanged();
                tiles.Reset();
            }
            if (now >= nextPreferences)
            {
                nextPreferences = now + 1000;
                var state = preference();
                var p = state.Color;
                selection = state.Options;
                iconColor = (selection & Decorations.Icons) == 0 ? null : state.Icons ?? p;
                if (p == null || selection == Decorations.None) { Close(); return; }
                if (p != current)
                {
                    current = p;
                    Content = null;
                }
            }
            const Decorations barOptions = Decorations.Taskbar | Decorations.TaskIcons;
            // Handle the taskbar before looking up the foreground app.
            // An inaccessible Explorer, Store or Start window must not
            // prevent the taskbar from coming up after sign-in.
            if (!positionOnly && now >= retryBar)
            {
                bool icons = (selection & Decorations.TaskIcons) != 0;
                bool lace = (selection & Decorations.Taskbar) != 0;
                try
                {
                    bar.Tick(contrast || !(icons || lace) ? null : current, icons, lace, iconColor);
                    session?.Publish(contrast ? TrimState.HighContrast : bar.State);
                }
                catch (Exception ex) when (Transient(ex))
                {
                    bar.Reset();
                    session?.Publish(TrimState.Retrying);
                    retryBar = now + 500;
                }
            }
            bool enabled = !contrast && (selection & ~barOptions) != 0;
            var front = enabled ? GetForegroundWindow() : IntPtr.Zero;
            if (guard.Resolve(front, app, front == IntPtr.Zero && enabled && IsVisible, now))
            {
                var owner = DecoratedOwner(front);
                if (active != owner || app == Decorations.None) app = Identify(owner);
                if (active != owner)
                {
                    active = owner;
                    hidden = IntPtr.Zero;
                    if (menu) Content = null;
                    menu = false;
                }
            }
            var hwnd = active;
            bool track = !contrast && app != Decorations.StartIcons && (selection & app) != 0 && hidden != hwnd;
            bool start = app == Decorations.StartIcons && (selection & Decorations.StartIcons) != 0;

            TrackWindow(track ? hwnd : IntPtr.Zero);
            // Events handle movement immediately. The timer checks preferences
            // and provides a fallback when a provider can't send events.
            bool quick = (track && locationHook == IntPtr.Zero) || bar.AwaitingIcons;
            var interval = TimeSpan.FromMilliseconds(quick ? 16 : start ? 60 : 100);
            if (timer.Interval != interval) timer.Interval = interval;

            // A disappearing tray or a stale Start control must not reset
            // the other surfaces or the active Explorer frame.
            if (!start || contrast || iconColor == null) tiles.Reset();
            else if (now >= retryTiles)
            {
                try { tiles.Update(hwnd, iconColor, now); }
                catch (Exception ex) when (Transient(ex))
                {
                    tiles.Reset();
                    retryTiles = now + 120;
                }
            }
            if (now < retryFrame) return;
            try { UpdateFrame(track, now); }
            catch (Exception ex) when (Transient(ex))
            {
                // A failed move should not tear down the taskbar and Start.
                HideOverlays();
                retryFrame = now + 100;
            }
        }

        void UpdateFrame(bool track, long now)
        {
            Rect bounds = Rect.Empty, work = Rect.Empty;
            double scale = 1;
            var status = track ? ReadFrame(active, out bounds, out work, out scale) : FrameStatus.Hidden;
            if (guard.KeepBounds(active, status, now)) return;
            if (status != FrameStatus.Ready)
            {
                HideOverlays();
                return;
            }
            if (menu && !IsMouseOver)
            {
                if (dismissMenu == 0) dismissMenu = now + 1500;
                else if (now >= dismissMenu) { menu = false; Content = null; }
            }
            else dismissMenu = 0;
            ShowFrame(bounds, work, scale, now);
        }
    }
}
