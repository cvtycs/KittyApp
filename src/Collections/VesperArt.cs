using System;
using System.Windows;
using System.Windows.Media;
using static BowCursor.Ink;

namespace BowCursor
{
    internal sealed partial class VesperArt : PackArt
    {
        internal static readonly Brush Void = Color("#09090C"), Soot = Color("#121216"), Char = Color("#212126"), Steel = Color("#8C8D99"), Pearl = Color("#EFEFF4"), Smoke = Color("#51535F");
        static readonly Brush Blade = Metal(26, "#92939D", "#FFFFFF", "#B0B1C0", "#EDEDF7", "#8C8D95", "#EEEDF8");
        static readonly Brush RimLight = Metal(77, "#FFFFFF", "#B6B6C5", "#858496", "#FBFAFF", "#94939F");
        static readonly Brush Gun = Metal(72, "#42424B", "#26262E", "#18181F", "#0C0D11");
        static readonly Brush Moon = Metal(31, "#FFFFFF", "#ECEBF7", "#A09FAC", "#F1F1F7", "#A4A4B5");
        public VesperArt() : base("#09090C") { }
        static Brush Metal(double angle, params string[] stops)
        {
            var b = new LinearGradientBrush(Colors.White, Colors.Black, angle);
            b.GradientStops.Clear();
            for (int i = 0; i < stops.Length; i++)
                b.GradientStops.Add(new GradientStop(((SolidColorBrush)Color(stops[i])).Color, i / (stops.Length - 1.0)));
            b.Freeze(); return b;
        }
        internal static void Both(Ink d, Action action)
        {
            action(); d.Dc.PushTransform(new ScaleTransform(-1, 1)); action(); d.Dc.Pop();
        }
        internal static void Gleam(Ink d, double x, double y, double size, Brush b = null)
        {
            d.At(x, y, size / 20, 0, () => d.Path("M0 -12 C.9 -2.5 1 -1.5 8 0 C1 1.5 .9 2.5 0 12 C-.9 2.5 -1 1.5 -8 0 C-1 -1.5 -.9 -2.5 0 -12Z", b ?? Pearl));
        }
        internal static void Jewel(Ink d, double x, double y, double length, bool black = false)
        {
            d.At(x, y, length / 20, 0, () =>
            {
                d.Path("M0 -10 L6 0 L0 10 L-6 0Z", black ? Void : Blade, black ? Pearl : Void, 1.3);
                d.Path("M0 -8 L4.6 0 L0 8Z", black ? Smoke : Steel);
                d.Path("M0 -8 L-4.6 0 H0Z", black ? Steel : White);
            });
        }
        internal static readonly Brush Pewter = Metal(48, "#BABBC5", "#DFDFE4", "#A6A7B2", "#D1D1D7", "#90919B");
        static readonly Brush Niello = Metal(60, "#41414C", "#17181E", "#303038", "#14141A");
        public override void Emblem(Ink d, bool detail)
        {
            if (!detail) { Jewel(d, 0, 0, 72, true); return; }
            d.Stroke("M0 -47 V-32", Steel, 1.3);
            d.Oval(0, -37, 3, 5, Void, Pewter, 1);
            const string frame = "M0 -33 Q14 -18 22 0 Q16 17 0 39 Q-16 17 -22 0 Q-14 -18 0 -33Z";
            d.Path(frame, Niello, Void, 3.8);
            d.Stroke(frame, Pewter, 1.45);
            d.Path("M0 -28 L16 0 L0 33 L-16 0Z", Gun, Pewter, .85);
            d.Path("M0 -28 L-16 0 L-7 -4Z", Pewter);
            d.Path("M0 -28 L16 0 L7 -4Z M-16 0 L0 33 L-7 -4Z", Smoke);
            d.Path("M16 0 L0 33 L7 -4Z", Steel);
            d.Path("M0 -28 L-7 -4 L0 33 L7 -4Z", Niello);
            d.Stroke("M-7 -4 L0 -28 L7 -4", Steel, .6);
            d.Oval(0, 43, 1.75, 1.75, Pewter);
        }
        public override void Ornament(Ink d) => Emblem(d, false);
        public override void Badge(Ink d) => Mark(d, 31, 29, 59, 0, true);
        public override void Corners(Ink d, double w, double h)
        {
            void Side()
            {
                d.Path("M2 32 V9 Q2 2 9 2 H34 Q14 4 10 10 Q5 14 2 32Z", Blade, Void, .8);
                Jewel(d, 8, 8, 12, true); Gleam(d, 21, 3, 7); Gleam(d, 3, 21, 7);
            }
            Side(); d.At(w, h, 1, 180, Side); d.At(w, 0, 1, 90, Side); d.At(0, h, 1, -90, Side);
        }
        public override void Rim(Ink d) => d.Stroke("M-9 .7 H9", Smoke, .75);
        public override void Trim(Ink d, double x, double y, double width, double span)
        {
            d.At(x, y, Math.Min(1, span / 280), 0, () =>
            {
                d.Stroke("M-112 14 Q0 4 112 14", Steel, .85);
                d.Oval(0, 9, 2, 2, Pewter, Void, .8);
            });
        }
        internal static void Chain(Ink d, double x0, double y0, double x1, double y1, double sag, double scale)
        {
            int n = (int)Math.Max(2, Math.Round(Math.Sqrt(Math.Pow(x0 - x1, 2) + Math.Pow(y0 - y1, 2) + sag * sag * 4) / (5.25 * scale)));
            for (int i = 0; i <= n; i++)
            {
                double t = i / (double)n, x = x0 + (x1 - x0) * t, y = y0 + (y1 - y0) * t + 4 * t * (1 - t) * sag;
                double a = 180 / Math.PI * Math.Atan2(y1 - y0 + 4 * sag * (1 - 2 * t), x1 - x0);
                d.At(x, y, scale, a, () =>
                {
                    if (i % 2 == 0)
                    {
                        d.Oval(0, 0, 3.8, 1.9, null, RimLight, 1);
                        d.Stroke("M-2 -1.6 Q0 -2.1 1.2 -1.7", White, .68);
                    }
                    else d.Stroke("M-3.4 0 H3.4", Steel, 1.35);
                });
            }
        }
        internal static void Regalia(Ink d, bool chain)
        {
            Both(d, () =>
            {
                if (chain)
                {
                    d.Dc.PushOpacity(.58);
                    Chain(d, 1, -78, 212, -121, 35, .95);
                    d.Dc.Pop();
                }
                Gleam(d, 86, 3, 11, Steel);
                d.Oval(102, -16, .96, .96, Steel);
                d.Oval(73, 24, .87, .87, Steel);
            });
            d.P.Art.Mark(d, 0, 0, 168, 0, true);
        }
        protected override void Scene(Ink d)
        {
            d.Dc.DrawRectangle(Void, null, new Rect(0, 0, 936, 200));
            d.At(701, 100, 1, 0, () =>
            {
                d.Oval(0, 0, 285, 206, new RadialGradientBrush(ColorsFor("#222229"), ColorsFor("#000E0E11")));
                Regalia(d, true);
            });
        }
        static System.Windows.Media.Color ColorsFor(string s) => ((SolidColorBrush)Color(s)).Color;
    }
}
