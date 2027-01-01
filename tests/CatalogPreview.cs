using System;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using BowCursor;

static partial class Checks
{
    // One comparison sheet, rendered from the same artwork as the app and ZIP files.
    static void CatalogPreview(bool english)
    {
        const int width = 1220, gap = 20, margin = 32, cardHeight = 194;
        const int cardWidth = (width - 2 * margin - gap) / 2;
        var packs = Catalog.Collections;
        var groups = packs.GroupBy(c => c.HasTheme).OrderByDescending(g => g.Key)
            .Select(g => (Theme: g.Key, Packs: g.ToArray())).ToArray();
        int height = margin * 2 + 56 + groups.Sum(g => 70 + (g.Packs.Length + 1) / 2 * (cardHeight + gap));
        var visual = new DrawingVisual();
        var muted = Ink.Color("#BFCADE");
        var surface = Ink.Color("#1D202C");
        var border = new Pen(Ink.Color("#373C4B"), 1.2);
        var face = new Typeface("Segoe UI Semibold");
        var roles = new[] { "Arrow", "Hand", "Wait", "NWPen" }.Select(k => Role.All.Single(r => r.Key == k)).ToArray();
        var icons = new[] { "folder", "chrome", "settings", "vscode", "telegram" };
        using (var dc = visual.RenderOpen())
        {
            void Label(string value, double x, double y, double size, Brush brush, bool right = false)
            {
                var text = new FormattedText(value, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                    face, size, brush, 1.0);
                dc.DrawText(text, new Point(right ? x - text.Width : x, y));
            }

            dc.DrawRectangle(Ink.Color("#11131C"), null, new Rect(0, 0, width, height));
            var mascot = packs.Single(c => c.Art is KittyAppArt).Variants[0];
            dc.DrawImage(Companion.Badge(mascot), new Rect(margin, margin, 56, 52));
            Label("KittyApp", margin + 66, margin - 2, 39, Brushes.White);
            Label(english ? "17 cursors and 41 icons in every color" : "17 курсоров и 41 иконка в каждом цвете",
                width - margin, margin + 14, 20, muted, true);

            int top = margin + 56;
            foreach (var group in groups)
            {
                string title = group.Theme ? (english ? "Desktop themes" : "Темы рабочего стола") :
                    (english ? "Cursor and icon sets" : "Наборы курсоров и иконок");
                Label(title, margin, top + 16, 25, Brushes.White);
                top += 70;
                for (int i = 0; i < group.Packs.Length; i++)
                {
                    var pack = group.Packs[i];
                    var color = pack.Variants[0];
                    int x = margin + i % 2 * (cardWidth + gap), y = top + i / 2 * (cardHeight + gap);
                    var rect = new Rect(x, y, cardWidth, cardHeight);
                    dc.PushClip(new RectangleGeometry(rect, 18, 18));
                    dc.DrawRectangle(surface, null, rect);
                    dc.DrawImage(color.Cover, new Rect(x, y, cardWidth, 122));
                    Label(english ? pack.Name.English : pack.Name.Russian, x + 24, y + 24, 31, Brushes.White);
                    int count = pack.Variants.Length;
                    for (int j = 0; j < count; j++)
                        dc.DrawEllipse(pack.Variants[j].Main, null, new Point(x + 32 + 20 * j, y + 83), 7, 7);
                    string caption = count == 1 ? (english ? color.ColorName.English : color.ColorName.Russian)
                        : count + (english ? " colors" : count == 2 ? " цвета" : " цветов");
                    Label(caption, x + 29 + 20 * count, y + 68, 20, muted);
                    dc.DrawLine(border, new Point(x, y + 122), new Point(x + cardWidth, y + 122));
                    for (int j = 0; j < roles.Length; j++)
                        dc.DrawImage(roles[j].Draw(color), new Rect(x + 20 + j * 59, y + 135, 46, 46));
                    dc.DrawLine(border, new Point(x + 254, y + 139), new Point(x + 254, y + 177));
                    for (int j = 0; j < icons.Length; j++)
                        dc.DrawImage(IconArt.Preview(icons[j], color, 48), new Rect(x + 277 + j * 56, y + 134, 48, 48));
                    dc.Pop();
                    dc.DrawRoundedRectangle(null, border, rect, 18, 18);
                }
                top += (group.Packs.Length + 1) / 2 * (cardHeight + gap);
            }
        }
        Png(visual, english ? "artifacts/CatalogPreview-en.png" : "artifacts/CatalogPreview.png", width, height);
    }
}
