using System.Windows;
using System.Windows.Media;
using static BowCursor.Ink;

namespace BowCursor
{
    internal sealed class KoiArt : PackArt
    {
        public KoiArt() : base("#172B40") { }
        static readonly Brush Pool = Color("#113858");
        static readonly Brush Jade = Color("#46B49B");
        static readonly Brush Leaf = Color("#186D68");
        static readonly Brush Foam = Color("#91F3E2");
        static readonly Brush Blush = Color("#FFC9CC");
        static readonly Brush Pearl = Color("#FFFAE9");

        // A curved spine, forked tail and two overlapping fins.
        static void Fish(Ink d, Brush scales, Brush shade, bool detail)
        {
            double w = detail ? 2.8 : 5;
            const string tail = "M10 15 Q-4 18 -13 28 Q-3 31 6 29 Q-2 37 -13 45 Q12 47 21 24Z";
            const string fin = "M-14 -14 Q-22 8 -4 13 Q-1 -1 8 -7Z";
            const string body = "M-36 -16 C-52 -30 -35 -49 -11 -44 C26 -43 49 -6 22 24 Q15 32 8 24 Q20 -7 -12 -9 Q-26 -8 -36 -16Z";
            const string back = "M10 -33 Q31 -43 41 -24 Q35 -24 27 -12Z";
            d.Stroke(tail, White, w + 4);
            d.Stroke(fin, White, w + 4);
            d.Stroke(back, White, w + 4);
            d.Stroke(body, White, w + 4);
            d.Path(tail, Fade(Pearl, scales, 100), d.Line, w);
            d.Path(fin, scales, d.Line, w);
            d.Path(back, scales, d.Line, w);
            d.Path(body, Pearl, d.Line, w);
            d.Path("M-26 -40 C-18 -26 -10 -40 -6 -22 Q-2 -13 6 -21 Q12 -24 17 -30 Q-2 -47 -26 -40Z", scales);
            d.Path("M27 -20 C15 -17 13 -9 16 -3 Q19 2 28 1 Q33 -8 27 -20Z M13 16 L24 12 Q22 24 11 26Z", scales);
            d.Path("M-15 -11 Q-6 -26 1 -12Z", shade);
            if (detail)
            {
                d.Path("M0 -15 Q19 -33 32 -9 Q13 -16 6 -7Z", Pearl, d.Line, 2.4);
                d.Stroke("M7 39 L16 27 M-3 26 L9 23 M-10 -2 L-8 6 M25 -27 L34 -29", shade, 1.8);
                d.Stroke("M-38 -19 Q-47 -17 -46 -10 M-37 -32 Q-47 -38 -48 -33", Pearl, 1.7);
                d.Stroke("M-18 -34 Q-12 -37 -6 -35", White, 2.3);
            }
            d.Oval(-27, -25, detail ? 5 : 6, detail ? 5 : 6, d.Line);
            if (detail) d.Oval(-28, -27, 1.8, 1.8, White);
        }

        public override void Emblem(Ink d, bool detail) => Fish(d, d.P.Main, d.P.Dark, detail);

        public override void Ornament(Ink d) => Lotus(d, d.P.Tint, d.P.Main);

        static void Lotus(Ink d, Brush petal, Brush root)
        {
            const string bloom = "M0 -38 C9 -53 29 -41 20 -19 C42 -34 58 -3 30 9 C52 25 27 51 9 31 C6 53 -31 50 -22 22 C-48 34 -59 -2 -32 -8 C-53 -27 -22 -50 -12 -31Z";
            d.Path(bloom, Fade(Pearl, petal, 90), White, 10);
            d.Stroke(bloom, d.Line, 5);
            for (int i = 0; i < 5; i++)
                d.At(0, 0, 1, i * 72 + 8, () => d.Path("M-6 0 L0 -27 L6 0Z", root));
            d.Oval(0, 0, 12, 12, Gold, d.Line, 4.5);
        }

        static void Pad(Ink d)
        {
            d.Path("M1 0 L23 -25 A41 33 0 1 1 -2 -32Z", Fade(Jade, Leaf, 80), d.Line, 3.2);
            d.Stroke("M0 0 L26 8 M0 0 L-23 -17 M0 0 L-6 22", Foam, 1.8);
        }

        public override void IconMark(Ink d, string role, bool detail)
        {
            switch (role)
            {
                case "recycle": case "recycle-full": case "mail": case "notepad": case "chrome": case "vscode":
                case "windows": case "paint": case "steam": case "word": case "excel": case "powerpoint":
                    Ornament(d);
                    break;
                case "explorer": case "store":
                    d.At(0, 5, 1.14, 15, () => Pad(d));
                    Charm(d, 1, -8, 70);
                    break;
                default: Emblem(d, detail); break;
            }
        }

        public override bool DrawIcon(Ink d, string role, bool detail)
        {
            if (role != "folder" && role != "pictures") return false;
            var p = d.P;
            if (role == "folder")
            {
                const string tab = "M8 77 V24 Q8 14 19 14 H37 L49 25 H81 Q91 25 91 35 V77Z";
                d.Path(tab, p.Main, White, 8);
                d.Stroke(tab, d.Line, 4);
                d.Path("M16 49 V32 H82 V55Z", Pearl, d.Line, 3.2);
                const string flap = "M7 46 Q6 36 15 37 Q34 36 50 42 Q69 48 85 39 Q96 36 94 48 L90 79 Q89 87 80 87 H20 Q11 87 10 79Z";
                d.Path(flap, Pool, White, 7);
                d.Path(flap, Fade(Jade, Pool, 85), d.Line, 4);
                d.Stroke("M17 56 Q24 53 33 56 M26 75 Q36 73 44 75 M67 68 H83", Foam, 3);
                Mark(d, 52, 60, 53, -15, detail);
            }
            else
            {
                d.At(50, 50, 1, -7, () =>
                {
                    const string print = "M-37 -39 H37 V39 H-37Z";
                    d.Path(print, Pearl, White, 8);
                    d.Stroke(print, d.Line, 4);
                    d.Path("M-30 -32 H30 V23 H-30Z", Fade(p.Tint, p.Main, 90), d.Line, 3);
                    d.Oval(10, -13, 10, 10, Gold);
                    d.Path("M-29 7 L-14 -14 L3 5 L20 -6 L29 6 V22 H-29Z", Pool);
                    d.Path("M-29 7 Q-18 1 4 9 Q17 14 29 6 V22 H-29Z", Jade);
                    d.Stroke("M-22 12 H-12 M-9 17 H5", Pearl, 2.4);
                });
                Charm(d, 73, 71, 44);
            }
            return true;
        }

        protected override void Scene(Ink d)
        {
            var dc = d.Dc;
            var p = d.P;
            dc.DrawRectangle(Fade(d.Line, Pool, 45), null, new Rect(0, 0, 936, 200));
            d.Oval(727, 87, 320, 250, new RadialGradientBrush(((SolidColorBrush)Leaf).Color, Colors.Transparent));
            void Ripple(double x, double y, double s) => d.At(x, y, s, 0, () =>
            {
                dc.PushOpacity(.26);
                d.Oval(0, 0, 58, 46, null, Foam, 1.3);
                d.Oval(0, 0, 65, 53, null, Foam, 1.2);
                d.Stroke("M-91 19 Q-85 47 -46 62 M4 -71 Q59 -73 87 -32", Foam, 2.4);
                dc.Pop();
            });
            Ripple(710, 100, 1.58);
            Ripple(469, 11, 1.25);
            Ripple(871, 198, .81);
            d.At(502, 54, 1.18, 30, () => Pad(d));
            d.At(429, 84, .64, -48, () => Pad(d));
            d.At(877, 160, 1.13, -24, () => Pad(d));
            d.At(920, 121, .62, 33, () => Pad(d));
            d.At(728, 74, 1.36, -42, () => Fish(d, p.Main, p.Dark, true));
            d.At(666, 124, 1.19, 138, () => Fish(d, Gold, Color("#B75829"), true));
            d.At(495, 41, .67, -10, () => Lotus(d, Blush, p.Main));
            d.At(869, 143, .66, 18, () => Lotus(d, Blush, p.Main));
            d.At(564, 160, .38, -20, () => Lotus(d, Blush, p.Main));
            for (int i = 1; i < 13; i++)
            {
                double x = 363 + 163 * i % 565, y = 12 + 73 * i % 176;
                if (x > 592 && x < 798) continue;
                d.At(x, y, .5 + i % 4 * .2, i * 19, () =>
                {
                    d.Path("M0 -9 Q11 3 0 11 Q-9 4 0 -9Z", i % 2 == 0 ? Blush : Pearl);
                    d.Oval(-14, 4, 3.3, 3.3, null, Foam, 1.4);
                });
            }
        }

        public override void Arrow(PointerArt pen)
        {
            var d = pen.D;
            pen.Shape("M3 3 Q11 9 23 12 Q43 16 47 32 Q36 27 30 35 Q24 44 31 54 Q15 50 12 33 Q11 17 3 3Z", Enamel(d.P));
            d.Path("M7 9 Q17 20 34 22 Q20 20 21 41 Q17 31 16 24Z", Pearl);
            d.Stroke("M7 8 Q20 28 31 30", d.Line, 2.4);
            d.Oval(18, 19, 3.2, 3.2, White);
        }

        public override void Wait(PointerArt pen)
        {
            var d = pen.D;
            d.Oval(32, 32, 26, 26, Pool, White, 6);
            d.Oval(32, 32, 26, 26, null, d.Line, 3);
            d.Stroke("M14 42 A21 21 0 1 0 13 24", Foam, 2.2);
            Mark(d, 35, 32, 39, -15);
            d.Oval(16, 37, 3.2, 3.2, d.P.Soft);
            d.Oval(9, 30, 2.2, 2.2, White);
        }

        public override void Cursor(Role role, Ink d)
        {
            if (role.Key != "NWPen") { base.Cursor(role, d); return; }
            var pen = new PointerArt(d);
            pen.Shape("M4 59 Q10 54 11 45 Q12 34 29 32 L53 6 Q61 2 58 11 L34 40 Q31 58 4 59Z", Pearl);
            d.Path("M4 59 Q13 52 12 43 Q22 48 26 52Z", d.Line);
            d.Path("M23 33 L51 7 Q57 2 58 9 L34 44Z", d.P.Main, d.Line, 2.4);
            Charm(d, 46, 18, 30, -10);
        }

        public override void Rim(Ink d)
        {
            d.Path("M-9 0 C-4 0 0 8 9 1 C5 9 -5 7 -9 0Z", d.P.Main, White, .8);
            d.Stroke("M-6 0 Q0 5 5 1", Foam, 1.2);
        }
    }
}
