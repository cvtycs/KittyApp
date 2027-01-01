using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Interop;

namespace BowCursor
{
    // One non-activating, click-through layered window per visible taskbar.
    // Explorer's windows, settings, and z-order are never modified.
    internal sealed partial class TaskbarTrim : IDisposable
    {
        static readonly Stopwatch clock = Stopwatch.StartNew();
        [StructLayout(LayoutKind.Sequential)]
        struct Bounds
        {
            public int Left, Top, Right, Bottom;
            public Rect Rect => new Rect(Left, Top, Math.Max(0, Right - Left), Math.Max(0, Bottom - Top));
        }
        [StructLayout(LayoutKind.Sequential)]
        struct MonitorInfo { public int Size; public Bounds Monitor, Work; public uint Flags; }
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern IntPtr FindWindowEx(IntPtr parent, IntPtr previous, string name, string title);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr hwnd);
        [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr hwnd, out Bounds bounds);
        [DllImport("user32.dll")] static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint flags);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInfo info);
        [DllImport("user32.dll")] static extern uint GetDpiForWindow(IntPtr hwnd);
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr handle, out int processId);
        [StructLayout(LayoutKind.Sequential)] struct CursorPoint { public int X, Y; }
        [DllImport("user32.dll")] static extern bool GetCursorPos(out CursorPoint point);
        [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
        [DllImport("user32.dll")] static extern int GetSystemMetrics(int index);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr hwnd, StringBuilder name, int count);
        [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr hwnd, int attr, out Bounds bounds, int cb);
        [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr hwnd, int attr, out int value, int cb);

        static bool Cloaked(IntPtr hwnd, int mask)
        {
            const int cloaked = 14;
            return DwmGetWindowAttribute(hwnd, cloaked, out int flags, sizeof(int)) == 0 && (flags & mask) != 0;
        }

        static bool ShellCloaked(IntPtr hwnd) => Cloaked(hwnd, 2);

        [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr hwnd, uint command);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowLong(IntPtr hwnd, int index);
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int w, int h, int flags);

        // While a display mode is changing, Windows may still constrain
        // regular resizes to the previous desktop's maximum tracking size.
        // Reapply Explorer's physical bounds to our passive window only.
        // WM_WINDOWPOSCHANGED still lets WPF update the rendering surface.
        internal static void FitSurface(IntPtr window, Rect surface)
        {
            const int noZOrder = 4, noActivate = 16, noSendChanging = 0x0400;
            if (!SetWindowPos(window, IntPtr.Zero, (int)surface.X, (int)surface.Y,
                (int)surface.Width, (int)surface.Height, noActivate | noZOrder | noSendChanging))
                throw new System.ComponentModel.Win32Exception();
        }

        // Start can put both the tray and its own transparent surface above us.
        // Traverse only our immediate predecessors, never reorder shell windows.
        internal static bool Covered(IntPtr trim, IntPtr tray, IntPtr shell, Func<IntPtr, uint, IntPtr> neighbor)
        {
            const uint previous = 3;
            var above = trim;
            for (int i = 0; i < 32; ++i)
            {
                above = neighbor(above, previous);
                if (above == IntPtr.Zero) break;
                if (above == tray || above == shell) return true;
            }
            return false;
        }

        // Identify the shell once per foreground transition, including when
        // its window is still animating and not yet the size of the monitor.
        static bool? IsShell(IntPtr hwnd)
        {
            if (hwnd == IntPtr.Zero) return false;
            var name = new StringBuilder(128);
            GetClassName(hwnd, name, name.Capacity);
            switch (name.ToString())
            {
                case "Progman": case "WorkerW": case "Shell_TrayWnd": case "Shell_SecondaryTrayWnd": return true;
                case "CabinetWClass": return false; // Explorer can itself be fullscreen.
            }
            GetWindowThreadProcessId(hwnd, out int id);
            string process = Companion.ProcessName(id);
            return process.Length == 0 ? (bool?)null : MenuHost(process);
        }

        static Rect Front(IntPtr hwnd)
        {
            if (hwnd == IntPtr.Zero || !IsWindowVisible(hwnd) || IsIconic(hwnd) || Cloaked(hwnd, -1))
                return Rect.Empty;
            if ((DwmGetWindowAttribute(hwnd, 9, out Bounds b, Marshal.SizeOf(typeof(Bounds))) != 0 ||
                b.Right <= b.Left || b.Bottom <= b.Top) && !GetWindowRect(hwnd, out b)) return Rect.Empty;
            return b.Rect;
        }

        static readonly HashSet<string> shellHosts = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            { "StartMenuExperienceHost", "SearchHost", "SearchApp", "SearchUI", "ShellExperienceHost", "ShellHost" };
        internal static bool MenuHost(string process) => shellHosts.Contains(process);

        // A shell flyout can cover the entire tray even when GetWindow
        // reports no window above the trim. Keep a transparent, click-through
        // margin on the desktop side. No HWND move on open/close.
        internal static Rect SurfaceBounds(Rect bar, double scale, int edge, bool lace)
        {
            if (!lace || (edge != 0 && edge != 2)) return bar;
            double extra = Math.Ceiling(32 * scale);
            return new Rect(bar.Left, edge == 0 ? bar.Top - extra : bar.Top, bar.Width, bar.Height + extra);
        }

        static bool OnDisplay(Rect bar, Rect monitor) =>
            !bar.IsEmpty && Math.Min(bar.Width, bar.Height) >= 20 && monitor.Contains(bar);

        // An auto-hidden tray may reserve no work area. Only show its trim
        // when the entire tray is on screen and the pointer is over it.
        internal static bool Visible(Rect bar, Rect monitor, Rect work, Rect foreground, bool shell = false,
            bool revealed = false)
        {
            if (!OnDisplay(bar, monitor) || (!shell && Fills(foreground, monitor, work))) return false;
            return revealed || bar.Bottom <= work.Top + 2 || bar.Top >= work.Bottom - 2 ||
                bar.Right <= work.Left + 2 || bar.Left >= work.Right - 2;
        }

        // Only the opt-in icon mode requests shell IDs. Some IDs are paths,
        // so resolve them locally and retain only a role, never IDs or titles.
        const string AppButton = "Taskbar.TaskListButtonAutomationPeer";
        internal readonly struct ButtonInfo
        {
            public readonly Rect Bounds;
            public readonly bool App;
            public readonly bool Identified;
            public readonly string Role;
            public readonly bool Native;
            public ButtonInfo(Rect bounds, string controlClass, string id = null, ISet<string> native = null)
            {
                Bounds = bounds;
                App = controlClass == AppButton;
                Identified = App && !string.IsNullOrEmpty(id);
                Role = Identified ? ShellIconMap.Role(id) : null;
                // A shortcut for a browser is not proof that Windows is using
                // it for an additional profile or an installed web app.
                Native = Role != null && native?.Contains(Role) == true &&
                    !((Role == "chrome" && id.IndexOf("chrome.", StringComparison.OrdinalIgnoreCase) >= 0) ||
                      (Role == "edge" && id.IndexOf("msedge.", StringComparison.OrdinalIgnoreCase) >= 0));
            }
        }

        // These programs can show our .ico directly through their pinned
        // shortcut. Leave that native icon and all its animations uncovered.
        internal static string NativeRole(string location, string storage)
        {
            if (string.IsNullOrEmpty(location) || !location.EndsWith(".ico,0", StringComparison.OrdinalIgnoreCase))
                return null;
            foreach (var paletteKey in Catalog.InstalledKeys)
            {
                string prefix = Path.Combine(storage, paletteKey) + Path.DirectorySeparatorChar;
                if (!location.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) continue;
                string key = location.Substring(prefix.Length, location.Length - prefix.Length - ".ico,0".Length);
                return IconArt.Roles.FirstOrDefault(role => role.Equals(key, StringComparison.OrdinalIgnoreCase));
            }
            return null;
        }

        sealed class NativePins
        {
            readonly HashSet<string> roles = new HashSet<string>();
            long next;

            // Called by the layer's single background probe, never the UI.
            public ISet<string> Read()
            {
                long now = clock.ElapsedMilliseconds;
                if (now < next) return roles;
                next = now + 8000;
                string root = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
                if (string.IsNullOrEmpty(root) || root.StartsWith(@"\\", StringComparison.Ordinal)) return roles;
                string directory = Path.Combine(root, @"Microsoft\Internet Explorer\Quick Launch\User Pinned\TaskBar");
                string storage = Path.Combine(SchemeManager.UserFolder, "Icons");
                var found = new HashSet<string>();
                bool complete = true;
                try
                {
                    if (Directory.Exists(directory))
                    {
                        foreach (var file in Directory.EnumerateFiles(directory, "*.lnk").Take(128))
                        {
                            try
                            {
                                if ((File.GetAttributes(file) & FileAttributes.ReparsePoint) != 0) continue;
                                using (var shortcut = new ShellShortcut(file))
                                {
                                    string icon = shortcut.IconLocation;
                                    string role = NativeRole(icon, storage);
                                    if (role != null && File.Exists(icon.Substring(0, icon.Length - 2))) found.Add(role);
                                }
                            }
                            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is COMException)
                            { complete = false; } // A single unreadable pin must not stop the rest.
                        }
                    }
                }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
                { complete = false; }
                if (complete) roles.Clear();
                else next = now + 2000;
                roles.UnionWith(found);
                return roles;
            }
        }

        static ButtonInfo[] Buttons(IntPtr taskbar, NativePins pins)
        {
            try
            {
                var native = pins.Read();
                var root = AutomationElement.FromHandle(taskbar);
                var request = new CacheRequest { AutomationElementMode = AutomationElementMode.None };
                request.Add(AutomationElement.BoundingRectangleProperty);
                request.Add(AutomationElement.AutomationIdProperty);
                // Ask the provider for app buttons only. The clock, widgets,
                // search and notification area are never replacement targets.
                var filter = new PropertyCondition(AutomationElement.ClassNameProperty, AppButton);
                using (request.Activate())
                {
                    return root.FindAll(TreeScope.Descendants, filter).Cast<AutomationElement>()
                        .Select(e => new ButtonInfo(e.Cached.BoundingRectangle, AppButton,
                            e.Cached.AutomationId, native))
                        .Where(b => !b.Bounds.IsEmpty && b.Bounds.Width > 0 && b.Bounds.Height > 0).ToArray();
                }
            }
            catch (Exception) { return Array.Empty<ButtonInfo>(); } // Tray restart or unavailable UI Automation provider.
        }

        // Keep the entire ornament on the desktop side of the seam. Its
        // position must never depend on focus or an asynchronous UIA snapshot.
        internal static Rect EdgeSpace(double width, double height)
        {
            double span = Math.Min(264, width * .4);
            return new Rect(Math.Round(width * .74 - span * .5), 0, span, height);
        }

        // Only compact app buttons have a reliable icon center. Labelled or
        // cropped buttons, the tray, Start, Search and the clock stay native.
        internal static (Rect Icon, string Role)[] Slots(Rect bar, double scale, ButtonInfo[] buttons)
        {
            if (bar.Height >= bar.Width || bar.Height < 36 * scale) return Array.Empty<(Rect, string)>();
            var apps = buttons.Where(b => b.App && bar.Contains(b.Bounds) && b.Bounds.Width >= 36 * scale &&
                    b.Bounds.Width <= 64 * scale && b.Bounds.Height >= 32 * scale)
                .Distinct().ToArray();
            var slots = apps
                .Select(b =>
                {
                    var box = b.Bounds;
                    // Keep the 28-DIP canvas centered over the 24-DIP logo.
                    double side = Math.Round(Math.Max(26 * scale, Math.Min(28 * scale, box.Height - 10 * scale)));
                    double x = Math.Round(box.Left + (box.Width - side) / 2 - bar.Left);
                    double y = Math.Round(box.Top + (box.Height - side) / 2 - bar.Top);
                    bool native = b.Native && !apps.Any(other => other.Native && other.Role == b.Role && other.Bounds != box);
                    return (Icon: new Rect(x / scale, y / scale, side / scale, side / scale), Role: native ? null : b.Role);
                })
                .Distinct().OrderBy(slot => slot.Icon.Left).ToArray();
            // The shell can expose both old and new positions during an
            // animation. Wait for the next snapshot instead of mixing icons.
            for (int i = 1; i < slots.Length; i++)
                if (slots[i - 1].Icon.IntersectsWith(slots[i].Icon)) return Array.Empty<(Rect, string)>();
            return slots;
        }

        internal static bool Ready(ButtonInfo[] buttons, (Rect Icon, string Role)[] next)
            => next.Length > 0 && buttons.Any(b => b.Identified);

        // A brief loss of a subset of IDs can occur while an app switches
        // windows. An actual move or a different app must take effect at once.
        internal static bool Incomplete((Rect Icon, string Role)[] previous, (Rect Icon, string Role)[] sample)
        {
            if (previous.Length == 0 || sample.Length > previous.Length) return false;
            bool missing = sample.Length < previous.Length;
            foreach (var slot in sample)
            {
                int i = Array.FindIndex(previous, old => old.Icon == slot.Icon);
                if (i < 0 || (slot.Role != null && previous[i].Role != slot.Role)) return false;
                if (previous[i].Role != slot.Role) missing = true;
            }
            return missing;
        }

        // Start can lift the tray a second time at the end of its opening
        // animation. Reassert our position once after it settles, even if the
        // shell window isn't among the nearest neighbours. No permanent loop.
        internal struct OrderCheck
        {
            long next, settle;
            public bool Due(long now, bool transition, out bool force)
            {
                if (transition) settle = now + 320;
                force = transition || (settle != 0 && now >= settle);
                if (!force && now < next) return false;
                if (force && !transition) settle = 0;
                next = now + (settle != 0 ? 80 : 350);
                return true;
            }
        }

        public static DrawingImage Preview(Palette p, double width = 660, double height = 48,
            bool replaceIcons = false, bool lace = true, Palette iconPalette = null)
        {
            double extra = lace ? 32 : 0;
            double logicalWidth = width * (48 + extra) / height;
            var roles = new[] { "explorer", "chrome", "vscode", "edge", "telegram", "steam", "discord" };
            int count = Math.Min(roles.Length, (int)(logicalWidth / 44));
            double start = (logicalWidth - count * 44) / 2 + 8;
            var sample = roles.Take(count).Select((role, i) =>
                (new Rect(start + i * 44, 10, 28, 28), role)).ToArray();
            var art = Draw(p, logicalWidth, 48, Rect.Empty, false, sample, replaceIcons, lace, extra, iconPalette);
            return Ink.Picture(p, width, height, ink => ink.Dc.DrawImage(art, new Rect(0, 0, width, height)));
        }

        internal static DrawingImage Draw(Palette p, double width, double height, Rect space, bool top = false,
            (Rect Icon, string Role)[] slots = null, bool replaceIcons = false, bool lace = true,
            double extra = 0, Palette iconPalette = null)
        {
            return Ink.Picture(p, width, height + extra, ink =>
            {
                var dc = ink.Dc;
                bool raised = lace && extra > 0;
                if (raised)
                {
                    // The desktop stays transparent except for the scallops
                    // and the mascot. No copy of the buttons above the tray.
                    dc.PushTransform(new TranslateTransform(0, top ? height : 0));
                    dc.PushClip(new RectangleGeometry(new Rect(0, 0, width, extra)));
                    var ornament = EdgeSpace(width, height);
                    DrawRim(ink, width, extra, ornament, !top);
                    p.Art.Trim(ink, ornament.Left + ornament.Width / 2, top ? 15 : extra - 15,
                        Math.Min(38, height * .84), ornament.Width);
                    dc.Pop();
                    dc.Pop();
                }
                dc.PushTransform(new TranslateTransform(0, top ? 0 : extra));
                dc.PushClip(new RectangleGeometry(new Rect(0, 0, width, height)));
                if (lace)
                {
                    dc.PushOpacity(.11);
                    dc.DrawRectangle(p.Main, null, new Rect(0, 0, width, height));
                    dc.Pop();
                    if (!raised) DrawRim(ink, width, height, space, top);
                }
                if (slots != null && replaceIcons)
                    foreach (var slot in slots)
                        if (slot.Role != null)
                            dc.DrawImage(ShellIconMap.Preview(slot.Role, iconPalette ?? p, (int)Math.Round(slot.Icon.Width)), slot.Icon);
                dc.Pop();
                dc.Pop();
            });
        }

        static void DrawRim(Ink ink, double width, double height, Rect space, bool top)
        {
            var p = ink.P;
            var dc = ink.Dc;
            if (top) dc.PushTransform(new MatrixTransform(1, 0, 0, -1, 0, height));
            // The center of a button stays clear. Along the edge a translucent
            // satin border fades to transparent within the first few pixels.
            var blush = Ink.Fade(p.Soft, p.Main, 90);
            blush.GradientStops[1].Color = Colors.Transparent;
            dc.PushOpacity(.43);
            dc.DrawRectangle(blush, null, new Rect(0, 0, width, Math.Min(11, height * .25)));
            dc.Pop();
            dc.PushOpacity(.88);
            dc.DrawRectangle(p.Main, null, new Rect(0, 0, width, 1));
            dc.Pop();
            double count = Math.Max(1, Math.Round(width / 18)), step = width / count;
            for (int i = 0; i < count; i++)
            {
                double x = step * (i + .5);
                bool clear = !space.IsEmpty && x > space.Left + 9 && x < space.Right - 9;
                dc.PushOpacity(clear ? .97 : .74);
                dc.PushTransform(new TranslateTransform(x, 0));
                dc.PushTransform(new ScaleTransform(step / 18, (clear ? 1 : .72) * Math.Min(1, height / 40)));
                p.Art.Rim(ink);
                dc.Pop(); dc.Pop(); dc.Pop();
            }
            if (top) dc.Pop();
        }

        sealed class Layer
        {
            public readonly Window Window;
            readonly Image image = new Image { IsHitTestVisible = false, Stretch = Stretch.Fill };
            readonly Image backdrop = new Image { IsHitTestVisible = false, Stretch = Stretch.Fill };
            readonly Image buttonsLayer = new Image { IsHitTestVisible = false, Stretch = Stretch.Fill };
            readonly Func<IntPtr, ButtonInfo[]> readButtons;
            NativePins pins = new NativePins();
            sealed class Sample
            {
                public (Rect Icon, string Role)[] Marks;
                public Color[] Tones;
                public bool ColorOnly;
            }

            Task<Sample> probe;
            Task slowProbe;
            (Rect Icon, string Role)[] slots = Array.Empty<(Rect, string)>();
            Color[] tones = Array.Empty<Color>();
            long nextColor;
            int hovered = -1;
            long nextProbe, freshUntil, earliestProbe, probeExpires, settlingUntil, warmUntil;
            OrderCheck order;
            IntPtr lastForeground, handle;
            Rect probedBar;
            Rect position = Rect.Empty, surface = Rect.Empty;
            double dpi;
            int edge;
            Palette color, buttonColor;
            bool icons, lace, suspended, retryPartial;

            public Layer(Window window, Func<IntPtr, ButtonInfo[]> readButtons)
            {
                Window = window;
                this.readButtons = readButtons;
                Companion.Configure(Window, true);
                Window.IsHitTestVisible = false;
                Window.Content = new Grid { Children = { image, backdrop, buttonsLayer } };
            }

            // After a long movie the old button positions have expired. Pick
            // up the first fresh snapshot quickly, without spinning on a slow
            // provider or polling faster through the whole fullscreen session.
            public bool AwaitingIcons => !suspended && probe != null && clock.ElapsedMilliseconds < warmUntil;

            public bool ProbeReady
            {
                get
                {
                    if (suspended) return false;
                    if (probe != null) return probe.IsCompleted;
                    if (!icons || position.Height >= position.Width) return false;
                    long now = clock.ElapsedMilliseconds;
                    return now >= settlingUntil && (now >= nextProbe || (nextColor != 0 && now >= nextColor));
                }
            }

            // WPF can still consider an overlay visible after Explorer, a
            // monitor or a virtual desktop transition moves its native HWND.
            bool InPlace()
            {
                if (handle == IntPtr.Zero || !IsWindowVisible(handle) || ShellCloaked(handle) ||
                    !GetWindowRect(handle, out var actual)) return false;
                // WPF can round one edge differently at fractional DPI.
                if (Math.Abs(actual.Left - surface.Left) > 1 || Math.Abs(actual.Right - surface.Right) > 1 ||
                    Math.Abs(actual.Top - surface.Top) > 1 || Math.Abs(actual.Bottom - surface.Bottom) > 1) return false;
                const int extended = -20, passive = 0x08000000 | 0x80 | 0x20;
                return (GetWindowLong(handle, extended) & passive) == passive;
            }

            public void Suspend()
            {
                if (!suspended) Recheck();
                suspended = true;
                if (Window.IsVisible) Window.Hide();
            }

            public void MaintainOrder(IntPtr tray, IntPtr shell, bool transition)
            {
                if (suspended || !Window.IsVisible) return;
                const int noMove = 2, noSize = 1, noActivate = 16, noOwnerOrder = 0x200;
                // HWND_TOP raises an already-topmost window within its group.
                // Only request TOPMOST when Windows actually removed the flag.
                const int extended = -20, topmost = 8;
                bool raised = (GetWindowLong(handle, extended) & topmost) != 0;
                bool due = order.Due(clock.ElapsedMilliseconds, transition, out bool force);
                if (raised && (!due || (!force && !Covered(handle, tray, shell, GetWindow)))) return;
                if (!SetWindowPos(handle, raised ? IntPtr.Zero : new IntPtr(-1), 0, 0, 0, 0,
                    noMove | noSize | noActivate | noOwnerOrder)) throw new System.ComponentModel.Win32Exception();
            }

            public bool OverApp(Point pointer)
            {
                int hit = -1;
                if (!suspended && position.Contains(pointer))
                {
                    var local = new Point((pointer.X - position.Left) / dpi, (pointer.Y - position.Top) / dpi);
                    for (int i = 0; i < slots.Length; ++i)
                        if (Rect.Inflate(slots[i].Icon, 6, 8).Contains(local)) { hit = i; break; }
                }
                if (hovered != hit)
                {
                    hovered = hit;
                    nextColor = clock.ElapsedMilliseconds + 120;
                }
                return hit >= 0;
            }

            // A probe that was already running must never repaint old icons
            // over reordered buttons, even if the tray itself didn't move.
            public void Recheck()
            {
                probedBar = Rect.Empty;
                warmUntil = 0;
                nextProbe = 0;
                nextColor = 0;
                order = default;
            }

            void Invalidate()
            {
                probedBar = Rect.Empty;
                warmUntil = 0;
                freshUntil = nextProbe = -1;
                nextColor = 0;
                hovered = -1;
                settlingUntil = 0;
                retryPartial = false;
            }

            public void BeginDrag()
            {
                Invalidate();
                if (suspended || !Window.IsVisible) return;
                // Only button coordinates are invalid while rearranging pins.
                // Keep the trim and the non-interactive surface in place.
                slots = Array.Empty<(Rect, string)>();
                tones = Array.Empty<Color>();
                backdrop.Source = buttonsLayer.Source = null;
                if (!lace) Window.Hide();
            }

            static Sample ReadButtons(Func<IntPtr, ButtonInfo[]> read, NativePins pins,
                IntPtr tray, Rect bar, double scale, (Rect Icon, string Role)[] previous,
                Color[] oldTones, bool layout)
            {
                var marks = previous;
                if (layout)
                {
                    var buttons = read != null ? read(tray) : Buttons(tray, pins);
                    marks = Slots(bar, scale, buttons);
                    if (!Ready(buttons, marks)) return null;
                }
                bool same = marks == previous || marks.SequenceEqual(previous);
                return new Sample
                {
                    Marks = same ? previous : marks,
                    Tones = TaskbarBackdrop.Read(tray, bar, scale, marks, same ? oldTones : null),
                    ColorOnly = !layout
                };
            }

            public void Update(IntPtr tray, Rect bar, Rect monitor, double scale, Palette palette,
                Palette iconPalette, bool replaceIcons, bool drawLace, IntPtr foreground, bool transition)
            {
                suspended = false;
                bool vertical = bar.Height > bar.Width;
                int orient = vertical ? (bar.Left - monitor.Left > monitor.Right - bar.Right ? 3 : 1)
                    : (bar.Top - monitor.Top > monitor.Bottom - bar.Bottom ? 0 : 2);
                bool moved = position != bar || scale != dpi || orient != edge;
                var bounds = SurfaceBounds(bar, scale, orient, drawLace);
                bool resized = bounds != surface;
                if (moved || icons != replaceIcons) Invalidate();
                var marks = slots;
                var shades = tones;
                long now = clock.ElapsedMilliseconds;
                if (transition && now <= freshUntil)
                {
                    // Ignore the transient automation tree while the shell
                    // changes focus. Re-query immediately after the animation.
                    settlingUntil = now + 360;
                    nextProbe = settlingUntil;
                    probedBar = Rect.Empty;
                }
                if (ShellProbe.Retire(ref probe, ref slowProbe, now, probeExpires))
                {
                    // The retired worker still owns its mutable shortcut cache.
                    pins = new NativePins();
                    nextProbe = 0;
                }
                if (probe != null && probe.IsCompleted)
                {
                    if (bar == probedBar && !probe.IsFaulted && !probe.IsCanceled && now <= probeExpires)
                    {
                        var sample = probe.Result;
                        if (sample == null) nextProbe = Math.Min(nextProbe, now + 500);
                        else if (sample.ColorOnly)
                        {
                            // Never extend a stale UI Automation snapshot with color reads.
                            if (sample.Marks == slots) shades = sample.Tones;
                        }
                        else if (!retryPartial && Incomplete(slots, sample.Marks))
                        {
                            retryPartial = true;
                            nextProbe = now + 250;
                        }
                        else
                        {
                            retryPartial = false;
                            marks = sample.Marks;
                            shades = sample.Tones;
                            // Allow transient UIA failures. Never reuse stale
                            // coordinates after a monitor or mode change.
                            freshUntil = now + 10000;
                        }
                    }
                    probe = null;
                }
                if (now > freshUntil && now >= settlingUntil)
                {
                    marks = Array.Empty<(Rect, string)>();
                    shades = Array.Empty<Color>();
                }
                if (!vertical && replaceIcons && probe == null && now >= settlingUntil)
                {
                    bool focus = foreground != lastForeground;
                    bool layout = moved || now >= nextProbe || (focus && now >= earliestProbe);
                    // The regular layout probe also tracks app notifications
                    // that don't change focus or the order of the buttons.
                    bool paint = nextColor != 0 && now >= nextColor;
                    if (layout || (paint && marks.Length > 0))
                    {
                        probedBar = bar;
                        var cache = pins;
                        var read = readButtons;
                        probe = Task.Run(() => ReadButtons(read, cache, tray, bar, scale, marks, shades, layout));
                        probeExpires = now + 3000;
                        warmUntil = layout && marks.Length == 0 ? now + 160 : 0;
                        if (paint) nextColor = 0;
                        if (layout)
                        {
                            lastForeground = foreground;
                            earliestProbe = now + 500;
                            nextProbe = now + 1500;
                            if (focus) nextColor = now + 250;
                        }
                    }
                    else if (paint) nextColor = 0;
                }
                bool changed = moved || color != palette || lace != drawLace;
                if (changed && replaceIcons) nextColor = now + 250;
                bool iconsChanged = changed || icons != replaceIcons || buttonColor != iconPalette ||
                    (slots != marks && !slots.SequenceEqual(marks));
                double width = (vertical ? bar.Height : bar.Width) / scale;
                double height = (vertical ? bar.Width : bar.Height) / scale;
                double extra = (bounds.Height - bar.Height) / scale;
                if (changed)
                {
                    lace = drawLace;
                    image.LayoutTransform = vertical ? new RotateTransform(orient * 90) : Transform.Identity;
                    position = bar;
                    surface = bounds;
                    dpi = scale;
                    edge = orient;
                    color = palette;
                    image.Source = lace ? Draw(color, width, height, Rect.Empty, orient == 2, extra: extra) : null;
                }
                if (iconsChanged || (tones != shades && !tones.SequenceEqual(shades)))
                {
                    slots = marks;
                    tones = shades;
                    icons = replaceIcons;
                    buttonColor = iconPalette;
                    bool any = icons && marks.Any(s => s.Role != null);
                    backdrop.Source = any ? TaskbarBackdrop.Picture(buttonColor, width, height + extra,
                        orient == 2 ? 0 : extra, marks, tones) : null;
                    if (iconsChanged)
                        buttonsLayer.Source = any
                            ? Draw(buttonColor, width, height, Rect.Empty, orient == 2, marks, true, false, extra) : null;
                }
                if (!lace && !slots.Any(s => s.Role != null))
                {
                    if (Window.IsVisible) Window.Hide();
                    return;
                }
                if (resized || moved || !Window.IsVisible || !InPlace())
                {
                    Companion.MoveOverlay(Window, surface);
                    handle = new WindowInteropHelper(Window).Handle;
                    if (!InPlace() && IsWindowVisible(handle) && !ShellCloaked(handle))
                        FitSurface(handle, surface);
                    // A stale native window (e.g. hidden externally) must be
                    // rebuilt on the next layout, even with identical bounds.
                    if (!InPlace())
                    {
                        GetWindowRect(handle, out var actual);
                        throw new InvalidOperationException("Taskbar surface placement failed. Expected " + surface +
                            ", got " + actual.Rect + ", visible " + IsWindowVisible(handle) +
                            ", cloaked " + ShellCloaked(handle) + ", flags " + GetWindowLong(handle, -20));
                    }
                }
            }
        }

        internal sealed class DragState
        {
            Point? origin;
            long pressedAt;
            public bool Pressed => origin.HasValue;
            public bool Moving { get; private set; }
            public void Sample(Point pointer, bool down, long now)
            {
                if (!down) { origin = null; Moving = false; return; }
                if (!Pressed) { origin = pointer; pressedAt = now; }
                // A normal click with a small pointer wobble is not a reorder.
                if (now - pressedAt >= 100 && (pointer - origin.Value).LengthSquared >= 16 * 16) Moving = true;
            }
        }

        internal readonly struct Tray
        {
            public readonly IntPtr Handle;
            public readonly Rect Bar, Monitor, Work;
            public readonly double Scale;
            public readonly bool Revealed;
            public Tray(IntPtr handle, Rect bar, Rect monitor, Rect work, double scale, bool revealed = false)
            {
                Handle = handle;
                Bar = bar;
                Monitor = monitor;
                Work = work;
                Scale = scale;
                Revealed = revealed;
            }
        }

        internal static IEnumerable<Tray> Detect()
        {
            var found = new HashSet<IntPtr>();
            foreach (string name in new[] { "Shell_TrayWnd", "Shell_SecondaryTrayWnd" })
            {
                IntPtr hwnd = IntPtr.Zero;
                // The shell can be replaced during enumeration.
                while ((hwnd = FindWindowEx(IntPtr.Zero, hwnd, name, null)) != IntPtr.Zero && found.Add(hwnd))
                {
                    var info = new MonitorInfo { Size = Marshal.SizeOf(typeof(MonitorInfo)) };
                    var screen = MonitorFromWindow(hwnd, 0);
                    if (!IsWindowVisible(hwnd) || ShellCloaked(hwnd) || !GetWindowRect(hwnd, out var bar) ||
                        !GetMonitorInfo(screen, ref info)) continue;
                    double scale = 1;
                    try { scale = Math.Max(1, GetDpiForWindow(hwnd) / 96d); }
                    catch (EntryPointNotFoundException) { }
                    var monitor = info.Monitor.Rect;
                    bool revealed = monitor.Contains(bar.Rect) && GetCursorPos(out var point) &&
                        bar.Rect.Contains(point.X, point.Y);
                    yield return new Tray(hwnd, Rect.Intersect(bar.Rect, monitor), monitor, info.Work.Rect, scale, revealed);
                }
            }
        }

        readonly Func<IEnumerable<Tray>> detect;
        readonly Func<Window> createWindow;
        readonly Func<IntPtr, ButtonInfo[]> readButtons;
        readonly Coverage coverage;
        internal TrimState State { get; private set; } = TrimState.WaitingForExplorer;
        internal event Action<Exception> RecoveryError;
        internal bool AwaitingIcons
        {
            get
            {
                foreach (var layer in layers.Values)
                    if (layer.AwaitingIcons) return true;
                return false;
            }
        }

        internal TaskbarTrim(Func<IEnumerable<Tray>> detect = null, Func<Window> createWindow = null,
            Func<IntPtr, ButtonInfo[]> readButtons = null, Coverage coverage = null)
        {
            this.detect = detect ?? Detect;
            this.createWindow = createWindow ?? (() => new Window());
            this.readButtons = readButtons;
            this.coverage = coverage ?? new Coverage();
        }

        void Remove(IntPtr handle)
        {
            if (!layers.TryGetValue(handle, out var layer)) return;
            layers.Remove(handle);
            try { layer.Window.Close(); }
            catch (InvalidOperationException) { /* Already closing during a shell transition. */ }
        }

        internal void Reset()
        {
            coverage.Clear();
            foreach (var id in layers.Keys.ToArray()) Remove(id);
            State = TrimState.WaitingForExplorer;
            active = shell = IntPtr.Zero;
            pendingHost = false;
            drag.Sample(default, false, 0);
            current = null;
            resume = 0;
        }

        internal void ShellChanged()
        {
            // TaskbarCreated can arrive after discovery or more than once.
            // Re-evaluate the shell now and keep any healthy surface in place.
            foreach (var layer in layers.Values) layer.Recheck();
            drag.Sample(default, false, 0);
            resume = 0;
            pendingHost = true;
            forceLayout = true;
        }

        readonly Dictionary<IntPtr, Layer> layers = new Dictionary<IntPtr, Layer>();
        readonly DragState drag = new DragState();
        readonly Cadence cadence = new Cadence();
        bool closed, replace, decorated, pendingHost, forceLayout;
        Palette current, buttons;
        long resume;
        IntPtr active, shell;

        internal enum Check { Idle, Order, Layout }

        internal sealed class Cadence
        {
            long nextOrder, nextLayout;

            public Check Due(long now, bool changed, bool snapshot)
            {
                if (changed || snapshot || now >= nextLayout)
                {
                    nextLayout = now + 500;
                    nextOrder = now + 80;
                    return Check.Layout;
                }
                if (now < nextOrder) return Check.Idle;
                nextOrder = now + 80;
                return Check.Order;
            }
        }

        void CheckDrag()
        {
            bool wasMoving = drag.Moving;
            if (GetCursorPos(out var point))
            {
                var pointer = new Point(point.X, point.Y);
                // Sample only the primary mouse button while over a taskbar
                // app or finishing its drag. No global input hooks.
                bool sample = drag.Pressed;
                foreach (var layer in layers.Values)
                    sample |= layer.OverApp(pointer);
                if (sample)
                {
                    const int swapButtons = 23, leftButton = 1, rightButton = 2;
                    int primary = GetSystemMetrics(swapButtons) == 0 ? leftButton : rightButton;
                    drag.Sample(pointer, GetAsyncKeyState(primary) < 0, clock.ElapsedMilliseconds);
                }
            }
            else drag.Sample(default, false, 0);
            if (drag.Moving)
            {
                if (!wasMoving)
                    foreach (var layer in layers.Values) layer.BeginDrag();
                return;
            }
            if (wasMoving) resume = clock.ElapsedMilliseconds + 120;
        }

        // The lightweight z-order check runs for lace alone, even during
        // Explorer move/size. Only icon replacement needs pointer sampling.
        public void Tick(Palette color, bool replaceIcons, bool lace, Palette iconColor = null)
        {
            if (closed) return;
            if (color == null || (!replaceIcons && !lace))
            {
                if (current != null) Update(null);
                return;
            }
            if (replaceIcons && replace && (layers.Count > 0 || drag.Pressed)) CheckDrag();
            var foreground = GetForegroundWindow();
            bool reordering = replaceIcons && (drag.Moving || clock.ElapsedMilliseconds < resume);
            bool changed = forceLayout || foreground != active || current != color || decorated != lace || buttons != (iconColor ?? color) ||
                replace != replaceIcons || (!reordering && resume != 0);
            bool ready = false;
            if (!reordering)
                foreach (var layer in layers.Values)
                    if (layer.ProbeReady) { ready = true; break; }
            switch (cadence.Due(clock.ElapsedMilliseconds, changed, ready))
            {
                case Check.Layout:
                    Refresh(color, replaceIcons, lace, foreground, iconColor);
                    break;
                case Check.Order:
                    if (coverage.Changed())
                    {
                        Refresh(color, replaceIcons, lace, foreground, iconColor);
                        break;
                    }
                    foreach (var pair in layers)
                    {
                        try { pair.Value.MaintainOrder(pair.Key, shell, false); }
                        catch (Exception ex) when (Companion.Transient(ex)) { State = TrimState.Retrying; }
                    }
                    break;
            }
        }

        public void Update(Palette color, bool replaceIcons = false, bool lace = true)
            => Refresh(color, replaceIcons, lace, color == null ? IntPtr.Zero : GetForegroundWindow());

        void Refresh(Palette color, bool replaceIcons, bool lace, IntPtr foreground, Palette iconColor = null)
        {
            if (closed) return;
            forceLayout = false;
            if (!replaceIcons && !lace) color = null;
            current = color;
            buttons = iconColor ?? color;
            replace = replaceIcons && color != null;
            decorated = lace;
            if (!replace) drag.Sample(default, false, 0);
            bool reordering = replace && (drag.Moving || clock.ElapsedMilliseconds < resume);
            if (!reordering) resume = 0;
            bool transition = false;
            if (active != foreground || pendingHost)
            {
                bool wasShell = shell != IntPtr.Zero;
                active = foreground;
                // A just-created Start/Search host may not have a readable
                // process yet. Retry at the next layout instead of caching
                // the wrong fullscreen classification until the menu closes.
                var host = IsShell(foreground);
                pendingHost = !host.HasValue;
                shell = host == true ? foreground : IntPtr.Zero;
                transition = wasShell || shell != IntPtr.Zero;
            }
            State = color == null || !lace ? TrimState.Idle : TrimState.WaitingForExplorer;
            coverage.Clear();
            if (color == null && layers.Count == 0) return;
            var seen = new HashSet<IntPtr>();
            if (color != null)
            {
                var front = shell == IntPtr.Zero ? Front(foreground) : Rect.Empty;
                foreach (var tray in detect())
                {
                    var hwnd = tray.Handle;
                    if (!seen.Add(hwnd)) continue;
                    try
                    {
                        bool fullscreen = coverage.Fullscreen(tray, foreground, front);
                        if (fullscreen || !Visible(tray.Bar, tray.Monitor, tray.Work, front, shell != IntPtr.Zero, tray.Revealed))
                        {
                            // Preserve the artwork for an instant return from
                            // fullscreen. A suspended layer never raises itself.
                            if (layers.TryGetValue(hwnd, out var hidden)) hidden.Suspend();
                            if (lace && (State == TrimState.WaitingForExplorer || (fullscreen && State == TrimState.AutoHidden)))
                                State = fullscreen ? TrimState.Fullscreen : TrimState.AutoHidden;
                            continue;
                        }
                        // Pause button reads during a pin drag, but still hide
                        // the ornament if a different screen goes fullscreen.
                        if (reordering)
                        {
                            if (lace && State != TrimState.Retrying && layers.TryGetValue(hwnd, out var existing) &&
                                existing.Window.IsVisible) State = TrimState.Visible;
                            continue;
                        }
                        if (!layers.TryGetValue(hwnd, out var layer)) layers[hwnd] = layer = new Layer(createWindow(), readButtons);
                        layer.Update(hwnd, tray.Bar, tray.Monitor, tray.Scale, color, buttons,
                            replace, lace, foreground, transition);
                        layer.MaintainOrder(hwnd, shell, transition);
                        if (lace && State != TrimState.Retrying) State = TrimState.Visible;
                    }
                    catch (Exception ex) when (Companion.Transient(ex))
                    {
                        // Only the failing monitor needs a new surface.
                        RecoveryError?.Invoke(ex);
                        Remove(hwnd);
                        State = TrimState.Retrying;
                    }
                }
            }
            foreach (var handle in layers.Keys.Where(h => !seen.Contains(h)).ToArray()) Remove(handle);
        }

        public void Dispose()
        {
            if (!closed) Reset();
            closed = true;
        }
    }
}
