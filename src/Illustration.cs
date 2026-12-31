using System;
using System.Windows;
using System.Windows.Media;

namespace BowCursor
{
    internal sealed class Palette
    {
        public readonly string Id, Name;
        public readonly Brush Main, Dark, Soft, Tint, Mist;
        public static Palette[] All => Catalog.Palettes;
        public Collection Owner { get; internal set; }
        public string Key => Owner.Id + "-" + Id;
        public string Folder => Owner.Title + " - " + Id + "/";
        public string Label => Owner.Title + " · " + Name;

        internal Palette(string id, string name, string main, string dark, string soft, string tint, string mist)
        {
            Id = id; Name = name;
            Main = Ink.Color(main); Dark = Ink.Color(dark); Soft = Ink.Color(soft);
            Tint = Ink.Color(tint); Mist = Ink.Color(mist);
        }
    }

    // All art uses the same curves in the gallery, the window banner and the CUR files.
    internal sealed class Ink
    {
        internal readonly DrawingContext Dc;
        internal readonly Palette P;
        internal readonly Brush Line;
        internal static readonly Brush White = Brushes.White, Gold = Color("#FFCE45"),
            Blush = Color("#FFAFBB"), Plum = Color("#462638");

        public Ink(DrawingContext dc, Palette palette, bool small = false)
        {
            Dc = dc; P = palette; Line = small ? Color("#321B2B") : Plum;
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
                double pen = mini ? 8.8 : 4.7;
                const string shape = "M20 61 Q15 36 22 15 Q26 4 37 7 Q54 10 70 22 Q97 16 130 22 Q154 5 169 9 Q183 14 179 60 C190 75 191 103 179 119 C166 139 142 149 101 149 C57 149 30 140 18 119 Q0 93 20 61Z";
                const string whiskers = "M29 88 L3 85 M29 102 L7 106 M35 115 L14 125 M171 87 L197 84 M171 101 L193 105 M165 114 L186 124";
                if (sticker)
                {
                    Stroke(shape, White, 18);
                    Stroke(whiskers, White, 16);
                    Oval(152, 32, 41, 31, White, White, 9);
                    Oval(177, 43, 20, 24, White);
                }
                Path(shape, White, Line, pen);
                if (!mini)
                {
                    Path("M16 99 C26 138 67 140 108 140 Q166 139 183 105 Q172 149 101 146 Q22 146 16 99", P.Mist);
                    Oval(46, 105, 12, 6.8, Blush); Oval(154, 105, 12, 6.8, Blush);
                    Stroke("M42 106 L44 103 M48 106 L50 103 M150 106 L152 103 M156 106 L158 103", White, 1.5);
                }
                else
                {
                    Oval(47, 108, 11, 6, Blush); Oval(153, 108, 11, 6, Blush);
                }
                Oval(60, 91, mini ? 8 : 6.3, mini ? 11 : 9.1, Line);
                Oval(140, 91, mini ? 8 : 6.3, mini ? 11 : 9.1, Line);
                Oval(100, 104, mini ? 10 : 8.6, mini ? 7 : 5.7, Gold, Line, mini ? 5 : 3.4);
                Stroke(whiskers, Line, mini ? 8 : 4.7);
                Bow(150, 34, mini ? 88 : 81, 20, mini, mini ? 7.4 : 4.5);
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
            d.Heart(434, 49, 24, 16, p.Main, White, 4);
            d.Sparkle(503, 124, 27, -7, Gold, Plum);
            d.Sparkle(463, 150, 13, 6, White, p.Main);
            d.Heart(542, 68, 33, -17, p.Main, Plum);
            d.Stroke("M530 62 Q531 58 535 59", White, 2.6);
            d.Heart(863, 113, 34, 17, p.Soft, Plum);
            d.Stroke("M856 104 Q859 101 861 103", White, 2.6);
            d.Sparkle(816, 49, 22, 10, Gold, Plum);
            d.Sparkle(904, 83, 14, -4, White, p.Main);
            d.Flower(869, 32, 29);
            d.Flower(404, 174, 25);
            d.Strawberry(368, 79, 47, 19);
            d.Strawberry(819, 190, 53, 21);
            d.Path("M611 220 Q619 156 677 143 Q743 136 778 215", p.Main, Plum, 6);
            d.Kitty(681, 106, 237, 6, false, true);
            d.Strawberry(590, 173, 85, -19);
            d.Oval(622, 194, 26, 21, White, Plum, 5);
            d.Oval(748, 191, 27, 22, White, Plum, 5);
        });
    }
}
