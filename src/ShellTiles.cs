using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using Condition = System.Windows.Automation.Condition;

namespace BowCursor
{
    // Optional decoration for recognized Start menu controls only.
    // Explorer folder icons come from the shell, never from overlay windows.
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
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int w, int h, int flags);

        internal readonly struct Tile
        {
            public readonly string Role;
            public readonly Rect Box;
            public Tile(string role, Rect box) { Role = role; Box = box; }
        }

        // Start can briefly return only a subset of its UIA tree. A new
        // control or a moved item, even an unthemed one, means the view changed.
        internal sealed class Layout
        {
            public readonly Tile[] Tiles;
            readonly HashSet<(Rect, int)> controls;

            public Layout(Tile[] tiles, HashSet<(Rect, int)> controls)
            {
                Tiles = tiles;
                this.controls = controls;
            }

            public bool HoldFor(Layout sample, long age) =>
                age < 600 && sample.Tiles.Length < Tiles.Length &&
                sample.controls.IsSubsetOf(controls) && sample.Tiles.All(t => Tiles.Contains(t));
        }

        static readonly Tile[] Empty = Array.Empty<Tile>();
        readonly List<Window> surfaces = new List<Window>();
        Tile[] shown = Empty;
        Task<Layout> query;
        Task slowQuery;
        Layout stable;
        IntPtr owner;
        Rect last = Rect.Empty;
        double lastDpi;
        Palette current;
        long next, requestedAt, lastSuccess;
        int generation, requested;

        // All UIA rectangles are physical pixels. Exclude cropped tiles,
        // search results, category groups, recommended documents and labels.
        internal static Rect IconBounds(Rect item, Rect host, double dpi, bool image, bool listRow = false)
        {
            if (item.IsEmpty || !host.Contains(item) || dpi <= 0) return Rect.Empty;
            double w = item.Width / dpi, h = item.Height / dpi;
            double x = item.Left + item.Width / 2, y = item.Top + item.Height / 2, size;
            if (image)
            {
                if (Math.Abs(w - h) > 3 || w < 22 || w > 50) return Rect.Empty;
                size = Math.Max(w, h) + 2;
            }
            else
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
            double side = Math.Round(size * dpi);
            var box = new Rect(Math.Round(x - side / 2), Math.Round(y - side / 2), side, side);
            return host.Contains(box) ? box : Rect.Empty;
        }

        static Layout Read(IntPtr hwnd, Rect frame, double dpi)
        {
            try
            {
                if (hwnd != GetForegroundWindow()) return null;
                var root = AutomationElement.FromHandle(hwnd);
                if (root == null) return null;
                var area = Rect.Intersect(frame, root.Current.BoundingRectangle);
                if (area.IsEmpty) return null;
                var kinds = new[] { ControlType.Image, ControlType.ListItem, ControlType.Button, ControlType.Group, ControlType.DataItem };
                var filter = new AndCondition(
                    new PropertyCondition(AutomationElement.IsOffscreenProperty, false),
                    new OrCondition(kinds.Select(k => (Condition)new PropertyCondition(AutomationElement.ControlTypeProperty, k)).ToArray()));
                var request = new CacheRequest { AutomationElementMode = AutomationElementMode.None };
                foreach (var prop in new[] { AutomationElement.NameProperty, AutomationElement.BoundingRectangleProperty,
                    AutomationElement.AutomationIdProperty, AutomationElement.ControlTypeProperty }) request.Add(prop);
                var result = new List<Tile>();
                var controls = new HashSet<(Rect, int)>();
                using (request.Activate())
                {
                    var items = root.FindAll(TreeScope.Descendants, filter).Cast<AutomationElement>()
                        .Take(256).Select(e => e.Cached).OrderByDescending(i => i.ControlType == ControlType.Image);
                    foreach (var item in items)
                    {
                        if ((!string.IsNullOrEmpty(item.AutomationId) || !string.IsNullOrEmpty(item.Name)) &&
                            area.IntersectsWith(item.BoundingRectangle))
                            controls.Add((item.BoundingRectangle, (item.AutomationId, item.Name).GetHashCode()));
                        bool image = item.ControlType == ControlType.Image;
                        var bounds = IconBounds(item.BoundingRectangle, area, dpi, image,
                            item.ControlType == ControlType.ListItem);
                        if (bounds.IsEmpty || result.Any(t => t.Box.IntersectsWith(bounds))) continue;
                        string role = ShellIconMap.Role(item.AutomationId, item.Name);
                        if (role == null) continue;
                        result.Add(new Tile(role, bounds));
                        if (result.Count == 24) break;
                    }
                }
                return new Layout(result.OrderBy(i => i.Box.Y).ThenBy(i => i.Box.X).ToArray(), controls);
            }
            catch (Exception) { return null; } // Shell closed, restarted, or UIA unavailable.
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
                bool opening = !surface.IsVisible;
                if (opening || i >= shown.Length || shown[i].Box != tile.Box)
                    Companion.MoveOverlay(surface, tile.Box);
                if (opening)
                {
                    // Reused windows may still be behind the newly opened menu.
                    const int noSize = 1, noMove = 2, noActivate = 16, noOwnerOrder = 0x200;
                    SetWindowPos(new WindowInteropHelper(surface).Handle, IntPtr.Zero, 0, 0, 0, 0,
                        noSize | noMove | noActivate | noOwnerOrder);
                }
            }
            for (int i = tiles.Length; i < surfaces.Count; i++)
                if (surfaces[i].IsVisible) surfaces[i].Hide();
            current = p;
            shown = tiles;
        }

        public void Update(IntPtr hwnd, Palette p, long now)
        {
            if (hwnd == IntPtr.Zero || !GetWindowRect(hwnd, out var r) || hwnd != GetForegroundWindow()) { Reset(); return; }
            var frame = r.Value;
            double dpi = 1;
            try { dpi = Math.Max(1, GetDpiForWindow(hwnd) / 96d); }
            catch (EntryPointNotFoundException) { }
            if (owner != hwnd || frame != last || lastDpi != dpi)
            {
                Reset();
                owner = hwnd;
                last = frame;
                lastDpi = dpi;
                next = now;
            }
            const int limit = 800;
            if (ShellProbe.Retire(ref query, ref slowQuery, now, requestedAt + limit)) next = now;
            if (query != null && query.IsCompleted)
            {
                // An unavailable provider is not an empty layout. Keep the
                // last valid result over brief failures, but clear immediately
                // on a real layout change or when focus leaves Start.
                if (generation == requested && !query.IsFaulted && !query.IsCanceled &&
                    now - requestedAt <= limit && query.Result != null)
                {
                    var sample = query.Result;
                    if (stable != null && stable.HoldFor(sample, now - lastSuccess))
                        next = Math.Min(next, now + 60);
                    else
                    {
                        stable = sample;
                        Show(sample.Tiles, p, dpi);
                        lastSuccess = now;
                    }
                }
                query = null;
            }
            if (shown.Length != 0 && now - lastSuccess > 1000)
            {
                stable = null;
                Show(Empty, p, dpi);
            }
            if (query != null || now < next) return;
            requested = generation;
            requestedAt = now;
            query = Task.Run(() => Read(hwnd, frame, dpi));
            next = now + (stable == null ? 120 : 240);
        }

        public void Reset()
        {
            if (owner == IntPtr.Zero) return;
            owner = IntPtr.Zero;
            generation++;
            stable = null;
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
