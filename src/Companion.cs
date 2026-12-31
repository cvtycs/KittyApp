using System;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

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
        Palette current, edgeColor, iconColor;
        Decorations selection, app;
        IntPtr active, hidden;
        Rect previous = Rect.Empty, anchor = Rect.Empty;
        bool menu, closed;
        double edgeScale;
        int corner;
        long nextPreferences, nextBar, dismissMenu, retryAfter;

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
                tiles.Dispose();
                bar.Dispose();
                foreach (var edge in edges) edge.Close();
            };
        }

        public void Start()
        {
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

        void Refresh()
        {
            if (clock.ElapsedMilliseconds < retryAfter) return;
            try { Follow(); }
            catch (Exception ex) when (ex is System.ComponentModel.Win32Exception ||
                ex is System.Runtime.InteropServices.COMException || ex is IOException)
            {
                // A restarting Explorer or a display transition should not turn
                // off an enabled theme for the rest of the session.
                if (closed) return;
                HideOverlays();
                tiles.Reset();
                bar.Update(null);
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

        // Windows reports native move/size loops even when the pointer pauses.
        // Snap animations and custom window chrome can also change the bounds
        // without such a loop. Wait for those changes to settle before showing.
        internal sealed class FrameMotion
        {
            Rect last = Rect.Empty;
            long resume;

            public void Reset() { last = Rect.Empty; resume = 0; }

            public bool Ready(bool moving, Rect frame, long now)
            {
                if (moving || (!last.IsEmpty && last != frame)) resume = now + 75;
                last = moving ? Rect.Empty : frame;
                return !moving && now >= resume;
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

        void ShowEdges(Rect frame, double scale)
        {
            bool redraw = edgeColor != current || edgeScale != scale || previous.Size != frame.Size;
            if (!redraw && previous == frame && edges[0].IsVisible) return;
            var positions = Edges(frame, scale);
            if (redraw)
            {
                var art = EdgeBrushes(current, frame, positions, scale);
                for (int i = 0; i < edges.Length; i++) edges[i].Content = new Border { Background = art[i] };
                edgeColor = current;
                edgeScale = scale;
            }
            for (int i = 0; i < edges.Length; i++) MoveOverlay(edges[i], positions[i]);
            previous = frame;
        }

        void Follow()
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
            var hwnd = contrast || (selection & ~barOptions) == 0 ? IntPtr.Zero : GetForegroundWindow();
            if (active != hwnd)
            {
                active = hwnd;
                app = Identify(hwnd);
                hidden = IntPtr.Zero;
                motion.Reset();
                if (menu) Content = null;
                menu = false;
            }
            bool track = !contrast && app != Decorations.StartIcons && (selection & app) != 0 && hidden != hwnd;
            bool start = app == Decorations.StartIcons && (selection & Decorations.StartIcons) != 0;
            bool home = app == Decorations.Explorer && (selection & Decorations.HomeIcons) != 0;
            var interval = TimeSpan.FromMilliseconds(track || start || home ? 32 : 100);
            if (timer.Interval != interval) timer.Interval = interval;

            bar.CheckDrag();
            bool moving = (track || home || (now >= nextBar && (selection & barOptions) != 0)) && Moving();
            if (!moving && now >= nextBar)
            {
                nextBar = now + 500;
                bool icons = (selection & Decorations.TaskIcons) != 0;
                bool lace = (selection & Decorations.Taskbar) != 0;
                bar.Update(contrast || !(icons || lace) ? null : icons ? iconColor : current, icons, lace);
            }
            if ((start || home) && !contrast && !moving && iconColor != null)
                tiles.Update(hwnd, start, iconColor, now);
            else tiles.Reset();
            Rect bounds = Rect.Empty, work = Rect.Empty;
            double scale = 1;
            if (!track || (!moving && !ReadFrame(hwnd, out bounds, out work, out scale)) ||
                !motion.Ready(moving, bounds, now))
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
            ShowEdges(bounds, scale);
            if (Content == null) Content = Panel(current, menu);
            var position = Place(bounds, work, scale, corner, menu);
            if (!IsVisible || anchor != position)
            {
                MoveOverlay(this, position);
                anchor = position;
            }
        }
    }
}
