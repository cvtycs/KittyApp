using System;
using System.Windows;
using System.Windows.Media;

namespace BowCursor
{
    internal sealed class Palette
    {
        public readonly string Id, Keywords;
        internal readonly Phrase ColorName;
        public string Name => ColorName.Text;
        public readonly Brush Main, Dark, Soft, Tint, Mist, Accent;
        public static Palette[] All => Catalog.Palettes;
        public Collection Owner { get; internal set; }
        public PackArt Art => Owner.Art;
        public string Key => Owner.Id + "-" + Id;
        // The published keys stay stable even when a color is renamed.
        public string Folder => Owner.Name.English + " - " + (Art is HelloKittyArt ? Id : ColorName.English) + "/";
        public string Label => Owner.Title + " · " + Name;
        readonly Lazy<ImageSource> cover;
        public ImageSource Cover => cover.Value;

        internal Palette(string id, Phrase name, string main, string dark, string soft, string tint, string mist,
            string accent = "#FFCE45", string keywords = "")
        {
            Id = id; ColorName = name; Keywords = keywords;
            Main = Ink.Color(main); Dark = Ink.Color(dark); Soft = Ink.Color(soft);
            Tint = Ink.Color(tint); Mist = Ink.Color(mist);
            Accent = Ink.Color(accent);
            cover = new Lazy<ImageSource>(() => Art.Cover(this));
        }
    }

    // All art uses the same curves in the gallery, the window banner and the CUR files.
    internal sealed class Ink
    {
        internal readonly DrawingContext Dc;
        internal readonly Palette P;
        internal readonly Brush Line;
        internal static readonly Brush White = Brushes.White, Gold = Color("#FFCE45"),
            Plum = Color("#32202B");

        public Ink(DrawingContext dc, Palette palette, bool small = false)
        {
            Dc = dc; P = palette; Line = palette.Art.Outline(small);
        }

        public static Brush Color(string value)
        {
            var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(value));
            b.Freeze();
            return b;
        }

        public static LinearGradientBrush Fade(Brush from, Brush to, double angle = 0)
        {
            return new LinearGradientBrush(((SolidColorBrush)from).Color, ((SolidColorBrush)to).Color, angle);
        }

        public static DrawingImage Picture(Palette p, double w, double h, Action<Ink> paint, bool small = false)
        {
            var group = new DrawingGroup();
            using (var ctx = group.Open())
            {
                var bounds = new Rect(0, 0, w, h);
                ctx.DrawRectangle(Brushes.Transparent, null, bounds);
                ctx.PushClip(new RectangleGeometry(bounds));
                paint(new Ink(ctx, p, small));
                ctx.Pop();
            }
            var img = new DrawingImage(group);
            img.Freeze();
            return img;
        }

        public void At(double x, double y, double scale, double degrees, Action paint)
        {
            Dc.PushTransform(new TranslateTransform(x, y));
            Dc.PushTransform(new RotateTransform(degrees));
            Dc.PushTransform(new ScaleTransform(scale, scale));
            paint();
            Dc.Pop(); Dc.Pop(); Dc.Pop();
        }

        static Pen Outline(Brush b, double weight) => b == null || weight <= 0 ? null :
            new Pen(b, weight) { LineJoin = PenLineJoin.Round, StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };

        public void Path(string data, Brush fill, Brush outline = null, double weight = 0)
            => Dc.DrawGeometry(fill, Outline(outline, weight), Geometry.Parse(data));
        public void Stroke(string data, Brush brush, double weight) => Path(data, null, brush, weight);
        public void Oval(double x, double y, double rx, double ry, Brush fill, Brush outline = null, double weight = 0)
            => Dc.DrawEllipse(fill, Outline(outline, weight), new Point(x, y), rx, ry);

        public void Bow(double cx, double cy, double width, double tilt, bool mini = false, double pen = 4.5)
        {
            At(cx, cy, width / 80, tilt, () =>
            {
                const string wings = "M 0 0 C -13 -14 -29 -26 -35 -14 C -40 -6 -40 10 -36 17 C -30 28 -12 15 0 4 C 14 17 29 27 35 17 C 41 6 40 -10 34 -17 Q 27 -26 0 0Z";
                Path(wings, P.Main, Line, pen);
                if (!mini)
                {
                    Path("M-12 -4 C-28 -8 -29 9 -10 7 M12 -4 C27 -9 30 8 10 7", P.Dark, Line, pen * .75);
                    Stroke("M -31 -7 Q -30 -13 -26 -12 M 23 -10 L 26 -11", White, 3.2);
                }
                Oval(0, 1, 12, 12.2, P.Main, Line, pen);
                if (!mini) Oval(-3, -3, 3, 2.4, P.Soft);
            });
        }

        // Head, including whiskers, is roughly 200 x 150 units. Keep the nose
        // and whiskers legible when the entire face is just 14 physical pixels.
        public void Kitty(double cx, double cy, double width, double angle, bool mini, bool sticker = false)
        {
            At(cx, cy, width / 200, angle, () =>
            {
                Dc.PushTransform(new TranslateTransform(-100, -78));
                double pen = mini ? 8.0 : 4.3;
                const string shape = "M30 52 Q27 31 34 15 Q36 9 44 10 Q57 11 75 23 Q99 18 123 22 Q144 9 160 10 Q173 11 170 52 C179 66 182 83 180 99 C177 134 147 148 100 148 C54 148 24 134 20 101 Q16 73 30 52 Z";
                const string whiskers = "M31 94 Q15 93 3 98 M32 109 Q17 111 9 117 M40 121 Q27 128 21 137 M169 94 Q185 92 197 96 M168 109 Q182 110 192 116 M160 121 Q172 126 181 135";
                const string ribbon = "M0 0 C-9 -15 -25 -33 -36 -19 C-43 -10 -44 11 -39 18 C-33 27 -17 22 0 7 C14 21 29 28 37 19 C45 10 43 -13 37 -19 C28 -30 11 -17 0 0 Z";
                if (sticker)
                {
                    Stroke(shape, White, 15);
                    Stroke(whiskers, White, 14);
                    At(145, 44, 1, 28, () => Stroke(ribbon, White, 15));
                }
                Path(shape, White, Line, pen);
                Stroke("M30 52 L36 47",Line,pen);
                Oval(57, 103, mini ? 7.6 : 6.4, mini ? 10.2 : 9.0, Line);
                Oval(143, 103, mini ? 7.6 : 6.4, mini ? 10.2 : 9.0, Line);
                Oval(100, 114, mini ? 9.5 : 7.6, mini ? 6.8 : 5.2, Gold, Line, mini ? 4.5 : 3.2);
                Stroke(whiskers, Line, mini ? 7.2 : 4.0);
                At(145, 44, 1, 28, () =>
                {
                    Path(ribbon,P.Main,Line,pen);
                    if (!mini)
                    {
                        Oval(-16, 1, 7.4, 8, P.Main, Line, 3.9);
                        Oval(16, 1, 7.4, 8, P.Main, Line, 3.9);
                    }
                    Oval(0, 1, 13.3, 13.5, P.Main, Line, pen);
                });
                Dc.Pop();
            });
        }

        public void Heart(double x, double y, double width, double angle, Brush fill, Brush stroke, double pen = 2.8)
        {
            At(x, y, width / 32, angle, () => Path("M0 13 C-3 10 -16 2 -16 -6 C-16 -16 -5 -18 0 -10 C5 -18 16 -16 16 -6 C16 2 3 10 0 13Z", fill, stroke, pen));
        }

        public void Sparkle(double x, double y, double s, double angle, Brush fill, Brush outline)
        {
            At(x, y, s / 32, angle, () => Path("M0 -19 Q2 -3 15 0 Q2 3 0 19 Q-3 3 -15 0 Q-3 -3 0 -19Z", fill, outline, 3));
        }

        void Strawberry(double x, double y, double width, double angle)
        {
            At(x, y, width / 80, angle, () =>
            {
                const string berry = "M0 -25 C30 -39 46 -20 36 5 C28 25 13 42 0 42 C-14 42 -35 15 -38 -3 C-42 -24 -25 -34 0 -25Z";
                const string leaf = "M-3 -28 Q-15 -41 -23 -33 Q-22 -27 -16 -26 Q-28 -25 -26 -14 Q-11 -12 -6 -19 Q-4 -9 3 -8 Q11 -11 9 -20 Q19 -14 27 -17 Q27 -26 14 -28 Q20 -34 16 -38 Q7 -39 2 -32 L2 -39 Q-1 -44 -5 -40Z";
                Stroke(berry, White, 13); Stroke(leaf, White, 13);
                Path(berry, Fade(Color("#FF8896"), Color("#FF355E"), 70), Line, 4);
                Path(leaf, Color("#9BDB89"), Line, 3.8);
                Stroke("M-30 -8 Q-31 -5 -29 1", White, 4);
                for (int i = -1; i <= 1; i++) Oval(17 * i, 0, 2.25, 3.6, Color("#FFF4B5"));
                Oval(-9, 15, 2.25, 3.6, White); Oval(9, 15, 2.25, 3.6, White); Oval(0, 28, 2, 3, White);
            });
        }

        void Flower(double x, double y, double width)
        {
            At(x, y, width / 40, -12, () =>
            {
                Path("M-6 -9 C-15 -27 13 -27 6 -9 C21 -21 29 3 10 4 C28 17 3 27 0 11 C-5 27 -27 15 -11 3 C-31 1 -18 -21 -6 -9Z", White, Line, 2.8);
                Oval(0, -1, 6, 6, Gold, Line, 2.5);
            });
        }

        public static ImageSource Banner(Palette p) => Picture(p, 936, 200, d =>
        {
            var dc = d.Dc;
            dc.DrawRectangle(Fade(p.Mist, p.Tint), null, new Rect(0, 0, 936, 200));
            dc.PushOpacityMask(Fade(Brushes.Transparent, White));
            dc.PushOpacity(.27);
            for (int i = 0; i < 936; i += 46) dc.DrawRectangle(White, null, new Rect(i, 0, 23, 200));
            for (int i = 0; i < 200; i += 46) dc.DrawRectangle(White, null, new Rect(0, i, 936, 23));
            dc.Pop(); dc.Pop();
            BannerArt(d, p);
        });

        public static ImageSource Cover(Palette p) => Picture(p, 936, 200, d =>
        {
            var dc = d.Dc;
            // Fade in image coordinates. At low window heights the artwork is
            // narrower than its card, so the left edge must stay transparent.
            var fade = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 0) };
            fade.GradientStops.Add(new GradientStop(Colors.Transparent, .04));
            fade.GradientStops.Add(new GradientStop(Colors.White, .62));
            dc.PushOpacityMask(fade);
            dc.DrawRectangle(Color("#19191D"), null, new Rect(0, 0, 936, 200));
            dc.PushOpacityMask(Fade(Brushes.Transparent, White));
            dc.PushOpacity(.23);
            dc.DrawRectangle(p.Main, null, new Rect(0, 0, 936, 200));
            dc.Pop();
            dc.PushOpacity(.045);
            for (int x = 0; x < 936; x += 24)
                for (int y = x % 48; y < 200; y += 48)
                    dc.DrawRectangle(White, null, new Rect(x, y, 24, 24));
            dc.Pop();
            dc.Pop();
            d.At(97, 16, .91, 0, () => BannerArt(d, p, true));
            dc.Pop();
        });

        static void BannerArt(Ink d, Palette p, bool cover = false)
        {
            d.Heart(434, 49, 24, 16, p.Main, White, 4);
            d.Sparkle(503, 124, 27, -7, Gold, Plum);
            d.Sparkle(463, 150, 13, 6, White, p.Main);
            d.Heart(542, 68, 33, -17, p.Main, Plum);
            d.Stroke("M530 62 Q531 58 535 59", White, 2.6);
            d.Heart(863, 113, 34, 17, p.Soft, Plum);
            d.Stroke("M856 104 Q859 101 861 103", White, 2.6);
            d.Sparkle(816, 49, 22, 10, Gold, Plum);
            d.Sparkle(904, 83, 14, -4, White, p.Main);
            if (!cover) d.Flower(869, 32, 29);
            d.Flower(cover ? 445 : 404, 174, 25);
            d.Strawberry(368, 79, 47, 19);
            d.Strawberry(819, 190, 53, 21);
            d.Path("M631 216 Q639 151 681 145 Q722 149 731 216", p.Main, Plum, 6);
            d.Kitty(681, 88, 194, -2, false, true);
            d.Strawberry(609, 178, 67, -19);
            d.Oval(641, 181, 17, 15.5, White, Plum, 4);
            d.Oval(721, 185, 17, 15.5, White, Plum, 4);
        }
    }
}
