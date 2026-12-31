using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using Condition = System.Windows.Automation.Condition;

namespace BowCursor
{
    // Start and Explorer Home may use package art even after the corresponding
    // shell link or desktop.ini has changed. Only decorate the visible icon
    // rectangles. Never change the native button, pin list or its action.
    internal sealed class ShellTiles : IDisposable
    {
        [StructLayout(LayoutKind.Sequential)]
        struct NativeRect
        {
            public int Left, Top, Right, Bottom;
            public Rect Value => new Rect(Left, Top, Math.Max(0, Right - Left), Math.Max(0, Bottom - Top));
        }
        [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr hwnd, out NativeRect bounds);
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern uint GetDpiForWindow(IntPtr hwnd);
        [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);

        internal readonly struct Tile
        {
            public readonly string Role;
            public readonly Rect Box;
            public Tile(string role, Rect box) { Role = role; Box = box; }
        }

        static readonly Tile[] Empty = Array.Empty<Tile>();
        readonly List<Window> surfaces = new List<Window>();
        Tile[] shown = Empty;
        Task<Tile[]> query;
        IntPtr owner;
        Rect last = Rect.Empty;
        Palette current;
        long next, expires;
        int generation, requested;

        internal static string FolderRole(string name)
        {
            switch ((name ?? "").Trim().ToLowerInvariant())
            {
                case "desktop": case "рабочий стол": return "desktop";
                case "downloads": case "загрузки": return "downloads";
                case "documents": case "документы": return "documents";
                case "pictures": case "изображения": return "pictures";
                case "music": case "музыка": return "music";
                case "videos": case "видео": return "videos";
                case "this pc": case "этот компьютер": return "pc";
                default: return "folder";
            }
        }

        // All UIA rectangles are physical pixels. Exclude cropped tiles,
        // search results, category groups, recommended documents and labels.
        internal static Rect IconBounds(Rect item, Rect host, double dpi, bool start, bool image, bool listRow = false)
        {
            if (item.IsEmpty || !host.Contains(item) || dpi <= 0) return Rect.Empty;
            double w = item.Width / dpi, h = item.Height / dpi;
            double x = item.Left + item.Width / 2, y = item.Top + item.Height / 2, size;
            if (image)
            {
                if (Math.Abs(w - h) > 3 || w < 22 || w > 50) return Rect.Empty;
                size = Math.Max(w, h) + 2;
            }
            else if (start)
            {
                if (listRow && w >= 144 && w <= 880 && h >= 30 && h <= 44)
                {
                    x = item.Left + 24 * dpi;
                    size = Math.Min(30, h - 2);
                }
                else if (w >= 74 && w <= 124 && h >= 66 && h <= 112)
                {
                    y = item.Top + Math.Round(h * .32) * dpi;
                    size = 36;
                }
                else if (w >= 38 && w <= 73 && h >= 38 && h <= 73 && Math.Abs(w - h) <= 6)
                    size = 34;
                else return Rect.Empty;
            }
            else
            {
                if (w < 166 || w > 450 || h < 52 || h > 82) return Rect.Empty;
                size = 48;
                x = item.Left + 32 * dpi;
            }
            double side = Math.Round(size * dpi);
            var box = new Rect(Math.Round(x - side / 2), Math.Round(y - side / 2), side, side);
            return host.Contains(box) ? box : Rect.Empty;
        }

        static readonly Condition Home = new AndCondition(
            new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Group),
            new OrCondition(new[] { "Quick access", "Быстрый доступ", "Панель быстрого доступа" }
                .Select(s => (Condition)new PropertyCondition(AutomationElement.NameProperty, s,
                    PropertyConditionFlags.IgnoreCase)).ToArray()));

        static Tile[] Read(IntPtr hwnd, bool start, Rect frame, double dpi)
        {
            try
            {
                if (hwnd != GetForegroundWindow()) return Empty;
                var root = AutomationElement.FromHandle(hwnd);
                if (!start) root = root.FindFirst(TreeScope.Descendants, Home);
                if (root == null) return Empty;
                var area = Rect.Intersect(frame, root.Current.BoundingRectangle);
                if (area.IsEmpty) return Empty;
                // Home lists can be extensive. Only the Quick access group
                // is used here, never a document view or search field.
                var kinds = start ? new[] { ControlType.Image, ControlType.ListItem, ControlType.Button, ControlType.Group, ControlType.DataItem }
                                  : new[] { ControlType.ListItem, ControlType.Image };
                var filter = new AndCondition(
                    new PropertyCondition(AutomationElement.IsOffscreenProperty, false),
                    new OrCondition(kinds.Select(k => (Condition)new PropertyCondition(AutomationElement.ControlTypeProperty, k)).ToArray()));
                var request = new CacheRequest { AutomationElementMode = AutomationElementMode.None };
                foreach (var prop in new[] { AutomationElement.NameProperty, AutomationElement.BoundingRectangleProperty,
                    AutomationElement.AutomationIdProperty, AutomationElement.ControlTypeProperty }) request.Add(prop);
                var result = new List<Tile>();
                using (request.Activate())
                {
                    var items = root.FindAll(TreeScope.Descendants, filter).Cast<AutomationElement>()
                        .Take(256).Select(e => e.Cached).OrderByDescending(i => i.ControlType == ControlType.Image);
                    foreach (var item in items)
                    {
                        bool image = item.ControlType == ControlType.Image;
                        var bounds = IconBounds(item.BoundingRectangle, area, dpi, start, image,
                            item.ControlType == ControlType.ListItem);
                        if (bounds.IsEmpty || result.Any(t => t.Box.IntersectsWith(bounds))) continue;
                        string role = start ? ShellIconMap.Role(item.AutomationId, item.Name) : FolderRole(item.Name);
                        if (role == null || (!start && image && role == "folder")) continue;
                        result.Add(new Tile(role, bounds));
                        if (result.Count == 24) break;
                    }
                }
                return result.OrderBy(i => i.Box.Y).ThenBy(i => i.Box.X).ToArray();
            }
            catch (Exception) { return Empty; } // Shell closed, restarted, or UIA unavailable.
        }

        internal static DrawingImage Picture(Palette p, string role, int size) =>
            Ink.Picture(p, size, size, ink =>
            {
                var rect = new Rect(.5, .5, size - 1, size - 1);
                ink.Dc.DrawRoundedRectangle(Ink.Fade(p.Mist, p.Tint, 75), new Pen(p.Soft, 1),
                    rect, size * .2, size * .2);
                ink.Dc.DrawImage(ShellIconMap.Preview(role, p, size), rect);
            });

        void Show(Tile[] tiles, Palette p, double dpi)
        {
            if (shown.SequenceEqual(tiles) && p == current) return;
            for (int i = 0; i < tiles.Length; i++)
            {
                var tile = tiles[i];
                if (surfaces.Count <= i)
                {
                    var layer = new Window { IsHitTestVisible = false };
                    Companion.Configure(layer, true);
                    surfaces.Add(layer);
                }
                var surface = surfaces[i];
                if (i >= shown.Length || shown[i].Role != tile.Role || current != p || shown[i].Box.Size != tile.Box.Size)
                    surface.Content = new Image { Source = Picture(p, tile.Role, (int)Math.Round(tile.Box.Width / dpi)), Stretch = Stretch.Fill };
                if (!surface.IsVisible || i >= shown.Length || shown[i].Box != tile.Box)
                    Companion.MoveOverlay(surface, tile.Box);
            }
            for (int i = tiles.Length; i < surfaces.Count; i++)
                if (surfaces[i].IsVisible) surfaces[i].Hide();
            current = p;
            shown = tiles;
        }

        public void Update(IntPtr hwnd, bool start, Palette p, long now)
        {
            if (hwnd == IntPtr.Zero || !GetWindowRect(hwnd, out var r) || hwnd != GetForegroundWindow() ||
                GetAsyncKeyState(1) < 0 || GetAsyncKeyState(2) < 0) { Reset(); return; }
            var frame = r.Value;
            if (owner != hwnd || frame != last)
            {
                Reset();
                owner = hwnd;
                last = frame;
                next = now + (start ? 135 : 100);
            }
            double dpi = 1;
            try { dpi = Math.Max(1, GetDpiForWindow(hwnd) / 96d); }
            catch (EntryPointNotFoundException) { }
            if (query != null && query.IsCompleted)
            {
                if (generation == requested && !query.IsFaulted && now <= expires)
                    Show(query.Result, p, dpi);
                query = null;
            }
            if (now > expires && shown.Length != 0) Show(Empty, p, dpi);
            if (query != null || now < next) return;
            int delay = start ? 240 : shown.Length != 0 ? 500 : 1600;
            requested = generation;
            query = Task.Run(() => Read(hwnd, start, frame, dpi));
            next = now + delay;
            expires = next + 400;
        }

        public void Reset()
        {
            if (owner == IntPtr.Zero) return;
            owner = IntPtr.Zero;
            generation++;
            foreach (var window in surfaces) if (window.IsVisible) window.Hide();
            shown = Empty;
        }

        public void Dispose()
        {
            Reset();
            foreach (var window in surfaces) window.Close();
            surfaces.Clear();
        }
    }
}
