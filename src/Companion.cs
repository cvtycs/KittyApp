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
        readonly Func<Palette> preference, iconPreference;
        readonly Func<Decorations> sections;
        readonly Action openHub, disable;
        readonly DispatcherTimer timer = new DispatcherTimer(DispatcherPriority.Background);
        readonly Stopwatch clock = Stopwatch.StartNew();
        readonly FrameMotion motion = new FrameMotion();
        readonly Window[] edges = { new Window(), new Window(), new Window(), new Window() };
        readonly TaskbarTrim bar = new TaskbarTrim();
        readonly ShellTiles tiles = new ShellTiles();
        readonly IntPtr[] frameHandles = new IntPtr[5];
        readonly Rect[] targets = new Rect[5], placed = new Rect[5];
        Palette current, iconColor;
        Decorations selection, app;
        IntPtr foreground, active, hidden;
        bool menu, closed;
        int corner;
        long nextPreferences, dismissMenu, retryAfter;

        internal Companion(Func<Palette> readPreference, Action openHub, Action disable, Func<Decorations> readDecorations, Func<Palette> readIcons = null)
        {
            preference = readPreference;
            iconPreference = readIcons;
            sections = readDecorations;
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
            if (!Directory.Exists(path)) throw new IOException("Эта папка недоступна.");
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

        void Refresh(bool positionOnly = false)
        {
            if (clock.ElapsedMilliseconds < retryAfter) return;
            try { Follow(positionOnly); }
            catch (Exception ex) when (ex is System.ComponentModel.Win32Exception ||
                ex is System.Runtime.InteropServices.COMException || ex is IOException)
            {
                // A restarting Explorer or a display transition should not turn
                // off an enabled theme for the rest of the session.
                if (closed) return;
                HideOverlays();
                tiles.Reset();
                bar.Update(null);
                TrackWindow(IntPtr.Zero);
                foreground = active = IntPtr.Zero;
                app = Decorations.None;
                retryAfter = clock.ElapsedMilliseconds + 1000;
            }
            catch (Exception)
            {
                // Never leave an invisible input surface over the foreground app.
                if (!closed) Close();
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
            if (now >= nextPreferences)
            {
                nextPreferences = now + 1000;
                var p = preference();
                selection = sections();
                iconColor = (selection & Decorations.Icons) == 0 ? null : iconPreference?.Invoke() ?? p;
                if (p == null || selection == Decorations.None) { Close(); return; }
                if (p != current)
                {
                    current = p;
                    Content = null;
                }
            }
            const Decorations barOptions = Decorations.Taskbar | Decorations.TaskIcons;
            var front = contrast || (selection & ~barOptions) == 0 ? IntPtr.Zero : GetForegroundWindow();
            var hwnd = front == foreground ? active : DecoratedOwner(front);
            foreground = front;
            if (active != hwnd)
            {
                active = hwnd;
                app = Identify(hwnd);
                hidden = IntPtr.Zero;
                if (menu) Content = null;
                menu = false;
            }
            bool track = !contrast && app != Decorations.StartIcons && (selection & app) != 0 && hidden != hwnd;
            bool start = app == Decorations.StartIcons && (selection & Decorations.StartIcons) != 0;

            TrackWindow(track ? hwnd : IntPtr.Zero);
            // Events handle movement immediately. The timer checks preferences
            // and provides a fallback when a provider can't send events.
            var interval = TimeSpan.FromMilliseconds(track && locationHook == IntPtr.Zero ? 16 : start ? 60 : 100);
            if (timer.Interval != interval) timer.Interval = interval;

            if (!positionOnly)
            {
                bool icons = (selection & Decorations.TaskIcons) != 0;
                bool lace = (selection & Decorations.Taskbar) != 0;
                bar.Tick(contrast || !(icons || lace) ? null : icons ? iconColor : current, icons, lace);
            }
            if (start && !contrast && iconColor != null)
                tiles.Update(hwnd, iconColor, now);
            else tiles.Reset();
            if (!track || !ReadFrame(hwnd, out Rect bounds, out Rect work, out double scale))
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
