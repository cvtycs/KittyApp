using System;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Threading;

namespace BowCursor
{
    internal sealed partial class Companion
    {
        readonly Func<Palette> preference;
        readonly Func<Decorations> sections;
        readonly Action openHub, disable;
        readonly DispatcherTimer timer = new DispatcherTimer(DispatcherPriority.Background);
        readonly Trim trim = new Trim();
        readonly Window frameWindow = new Window();
        readonly TaskbarTrim bar = new TaskbarTrim();
        Palette current;
        Decorations selection, app;
        IntPtr active, hidden;
        Rect previous = Rect.Empty, anchor = Rect.Empty;
        bool menu, closed;
        int corner, ticks, away;

        internal Companion(Func<Palette> readPreference, Action openHub, Action disable, Func<Decorations> readDecorations)
        {
            preference = readPreference;
            sections = readDecorations;
            this.openHub = openHub;
            this.disable = disable;
            Configure(this, false);
            Configure(frameWindow, true);
            frameWindow.Content = trim;
            Title = "KittyApp";
            timer.Interval = TimeSpan.FromMilliseconds(125);
            timer.Tick += (_, __) => Refresh();
            Closed += (_, __) =>
            {
                closed = true;
                timer.Stop();
                bar.Dispose();
                frameWindow.Close();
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
            Content = null;
            try { action(); }
            catch (Exception ex) { MessageBox.Show(ex.Message, "KittyApp", MessageBoxButton.OK, MessageBoxImage.Warning); }
            if (!closed) Refresh();
        }

        void Refresh()
        {
            try { Follow(); }
            catch (Exception)
            {
                // Never leave an invisible input surface over the foreground app.
                if (!closed) Close();
            }
        }

        void Follow()
        {
            int tick = ticks++ % 8;
            bool contrast = SystemParameters.HighContrast;
            if (tick == 0)
            {
                var p = preference();
                selection = sections();
                if (p == null || selection == Decorations.None) { Close(); return; }
                if (p != current)
                {
                    current = trim.Palette = p;
                    trim.InvalidateVisual();
                    Content = null;
                }
            }
            if (tick % 4 == 0)
                bar.Update(!contrast && (selection & Decorations.Taskbar) != 0 ? current : null);
            var hwnd = contrast || selection == Decorations.Taskbar ? IntPtr.Zero : GetForegroundWindow();
            if (active != hwnd)
            {
                active = hwnd;
                app = Identify(hwnd);
                hidden = IntPtr.Zero;
                menu = false;
                if (Content != null) Content = null;
            }
            if (contrast || (selection & app) == 0 || hidden == hwnd ||
                !ReadFrame(hwnd, out Rect bounds, out Rect work, out double scale))
            {
                if (IsVisible) Hide();
                if (frameWindow.IsVisible) frameWindow.Hide();
                menu = false;
                if (Content != null) Content = null;
                return;
            }
            if (menu && !IsMouseOver)
            {
                if (++away > 12) { menu = false; Content = null; }
            }
            else away = 0;
            if (!frameWindow.IsVisible || previous != bounds)
            {
                MoveOverlay(frameWindow, bounds);
                previous = bounds;
            }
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
