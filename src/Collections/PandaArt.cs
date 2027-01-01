using System.Windows;
using System.Windows.Media;
using static BowCursor.Ink;

namespace BowCursor
{
    internal sealed class PandaArt : PackArt
    {
        public PandaArt() : base("#152A32") { }

        static readonly Brush Fur = Color("#192632");
        static readonly Brush Shade = Color("#D6E4EC");
        static readonly Brush Blush = Color("#FFC5E5");
        static readonly Brush Jade = Color("#397D64");
        static readonly Brush Pine = Color("#1C4E4C");

        public override Brush Enamel(Palette p) => Fade(p.Soft, p.Main, 70);
        public override Brush Porcelain(Palette p) => Fade(White, Shade, 85);

        public override void Emblem(Ink d, bool detail)
        {
            foreach (int side in new[] { -1, 1 })
            {
                d.Oval(32 * side, -26, 15, 15, Fur, White, 5);
                d.Oval(32 * side, -26, 14, 14, Fur);
                if (detail) d.Oval(32 * side, -26, 7.5, 7, Pine);
            }
            const string face = "M-43 10 C-43 -17 -26 -35 0 -35 C26 -35 43 -17 43 10 C43 33 25 43 0 43 C-25 43 -43 33 -43 10Z";
            d.Stroke(face, White, detail ? 7 : 9);
            d.Path(face, White, Fur, detail ? 4 : 5);
            d.Path("M-40 12 Q-35 33 0 34 Q35 33 40 12 Q38 41 0 41 Q-38 41 -40 12", Shade);
            foreach (int side in new[] { -1, 1 })
            {
                d.At(side * 20, 2, 1, -side * 31, () => d.Oval(0, 0, 10.5, 15, Fur));
                d.Oval(side * 17 - 1, -2, detail ? 3.2 : 3.9, detail ? 3.2 : 3.9, White);
                if (detail)
                {
                    d.Oval(side * 21 - 1, 4, 1.4, 1.4, White);
                    d.Oval(side * 28, 16, 5.2, 2.8, Blush);
                }
            }
            d.Path("M-6 10 Q0 7 6 10 Q7 14 0 17 Q-7 14 -6 10Z", Fur);
            d.Stroke("M0 16 Q0 26 -9 20 M0 16 Q0 26 9 20", Fur, detail ? 2.8 : 3.6);
        }

        public override void Ornament(Ink d)
        {
            const string leaf = "M-32 31 Q-56 -27 43 -37 C45 11 14 52 -32 31Z";
            d.Stroke(leaf, White, 11);
            d.Path(leaf, d.P.Main, Fur, 6);
            d.Path("M-27 30 L38 -32 Q26 28 -12 32Z", Jade);
            d.Stroke("M-41 41 L20 -13 M-3 7 V-10", Fur, 5.4);
        }

        static void Paw(Ink d)
        {
            const string pad = "M-30 20 C-32 7 -12 3 -8 -5 Q0 -13 8 -5 C13 3 32 7 30 20 Q30 37 14 34 Q0 31 -14 34 Q-30 37 -30 20Z";
            d.Stroke(pad, White, 12);
            d.Path(pad, d.P.Accent, Fur, 6);
            for (int i = 0; i < 4; i++)
            {
                int x = i * 22 - 33, y = i == 0 || i == 3 ? -9 : -28;
                d.At(x, y, 1, x * .65, () =>
                {
                    d.Oval(0, 0, 8, 11, White, White, 11);
                    d.Oval(0, 0, 8, 11, d.P.Accent, Fur, 5.5);
                });
            }
        }

        public override void IconMark(Ink d, string role, bool detail)
        {
            switch (role)
            {
                case "windows": case "chrome": case "settings": case "mail": case "recycle": case "network":
                    Paw(d);
                    break;
                case "documents": case "word": case "excel": case "powerpoint":
                    Ornament(d);
                    break;
                default: Emblem(d, detail); break;
            }
        }

        static void Bamboo(Ink d, double x, double y, double scale, double tilt)
        {
            var p = d.P;
            d.At(x, y, scale, tilt, () =>
            {
                d.Path("M-11 -170 H11 V170 H-11Z", Fade(Jade, p.Main, 3), d.Line, 3);
                d.Stroke("M5 -153 V152", p.Soft, 2);
                for (int i = -1; i < 2; i++)
                    d.At(0, 72 * i, 1, 0, () => d.Path("M-11 -4 H11 Q18 0 11 4 H-11 Q-18 0 -11 -4Z", p.Soft, Pine, 3));
            });
        }

        protected override void Scene(Ink d)
        {
            var p = d.P;
            var dc = d.Dc;
            dc.DrawRectangle(Fade(Pine, Jade, 10), null, new Rect(0, 0, 936, 200));
            d.Oval(715, 108, 121, 121, Fade(p.Soft, p.Main, 80));
            dc.PushOpacity(.35);
            Bamboo(d, 448, 96, 1, -16);
            Bamboo(d, 509, 120, .82, -4);
            Bamboo(d, 812, 99, 1, 7);
            Bamboo(d, 890, 110, 1, 5);
            dc.Pop();
            Bamboo(d, 554, 115, .95, 15);
            Bamboo(d, 880, 78, 1.14, -10);
            Charm(d, 582, 67, 55, -17);
            Charm(d, 528, 58, 61, -81);
            Charm(d, 843, 64, 69, -93);
            Charm(d, 909, 72, 50, 8);
            d.Path("M406 206 Q494 125 611 172 Q735 211 850 162 Q907 143 946 169 V206Z", Pine);
            Mark(d, 709, 96, 172, -7, true);
            Bamboo(d, 713, 173, 1.02, 84);
            foreach (int side in new[] { -1, 1 })
                d.At(710 + side * 58, 172 - side * 6, 1, side * 12, () =>
                {
                    d.Oval(0, 0, 24, 21, Fur, White, 3);
                    d.Oval(-8, -4, 6, 3, Pine);
                });
            d.Sparkle(604, 123, 20, 8, White, Fur);
            d.Sparkle(812, 87, 30, -10, p.Accent, Fur);
        }

        public override void Arrow(PointerArt pen)
        {
            var d = pen.D;
            pen.Shape("M3 3 Q41 9 44 31 Q47 44 35 48 L25 35 Q21 32 19 36 L9 47Z", d.P.Main);
            d.Path("M6 7 L28 27 L14 34Z", White);
            d.Path("M9 8 Q32 16 39 28 L29 25Z", Jade);
            d.Stroke("M8 8 L34 36 M17 17 L25 16 M23 23 L21 29", Pine, 2.4);
        }

        public override void Wait(PointerArt pen)
        {
            var d = pen.D;
            d.Oval(32, 32, 26, 26, d.P.Mist, White, 6);
            d.Oval(32, 32, 26, 26, null, Fur, 3.3);
            d.Oval(32, 32, 21, 21, null, d.P.Main, 4);
            d.At(32, 32, .38, -13, () => Paw(d));
            Charm(d, 52, 16, 23, -10);
        }

        public override void Cursor(Role role, Ink d)
        {
            var p = d.P;
            var pen = new PointerArt(d);
            switch (role.Key)
            {
                case "Hand":
                    pen.Shape("M14 30 V10 C14 2 26 2 26 10 V20 C29 16 37 17 37 24 C39 19 47 21 47 27 C51 22 57 25 57 31 V38 Q57 45 50 53 V58 H20 L19 53 Q16 50 8 38 C2 31 8 26 14 30Z", Fur);
                    d.Oval(20, 12, 3.3, 5.2, p.Accent);
                    d.At(34, 39, .41, 0, () => Paw(d));
                    d.Path("M19 54 H51 V59 H19Z", p.Main, d.Line, 2);
                    break;
                case "NWPen":
                    pen.Shape("M4 59 L10 42 L42 10 Q51 2 58 10 Q62 15 53 24 L22 55Z", p.Main);
                    d.Path("M5 58 L11 42 L22 54Z", p.Soft, Fur, 2.4);
                    d.Path("M4 59 L8 50 L14 57Z", Fur);
                    d.Stroke("M16 42 L44 14", White, 2.7);
                    foreach (var i in new[] { 19, 32, 45 })
                        d.At(i, 64 - i, 1, 45, () => d.Path("M-9 -2 H9 Q12 0 9 2 H-9 Q-12 0 -9 -2Z", p.Soft, Fur, 2));
                    Charm(d, 46, 16, 28);
                    break;
                case "IBeam":
                    const string text = "M18 7 Q32 7 32 15 V49 Q32 57 18 57 M46 7 Q32 7 32 15 M32 49 Q32 57 46 57";
                    d.Stroke(text, White, 9.5);
                    d.Stroke(text, Fur, 7);
                    d.Stroke(text, p.Main, 3);
                    d.Path("M28 20 H36 V24 H28Z M28 40 H36 V44 H28Z", p.Soft, Fur, 2);
                    Charm(d, 46, 12, 24, 21);
                    break;
                case "No":
                    d.Oval(32, 32, 25, 25, p.Mist, White, 6);
                    d.Oval(32, 32, 25, 25, null, Fur, 3);
                    d.At(32, 32, .40, 0, () => Paw(d));
                    d.Stroke("M15 49 L49 15", Fur, 8);
                    d.Stroke("M15 49 L49 15", p.Main, 4);
                    break;
                default: pen.Paint(role.Key); break;
            }
        }

        public override bool DrawIcon(Ink d, string role, bool detail)
        {
            var p = d.P;
            void Shape(string path, Brush color)
            {
                d.Stroke(path, White, 8);
                d.Path(path, color, Fur, 4);
            }
            switch (role)
            {
                case "folder":
                case "explorer":
                    Shape("M8 76 V23 Q8 15 16 15 H36 L46 24 H82 Q91 24 91 33 V76Z", Jade);
                    d.Path("M16 57 V35 H84 V56Z", White, Fur, 4);
                    Mark(d, 54, 35, 57, -5, detail);
                    Shape("M6 54 Q6 45 14 45 H33 L45 50 H88 Q95 50 94 58 L90 81 Q89 88 81 88 H20 Q11 88 10 80Z", role == "folder" ? Enamel(p) : Porcelain(p));
                    d.Oval(35, 51, 8, 7, Fur);
                    d.Oval(74, 51, 8, 7, Fur);
                    if (role == "folder") Charm(d, 53, 69, 33);
                    else
                    {
                        d.Path("M12 71 H89 L88 80 Q88 88 78 88 H21 Q12 88 12 81Z", p.Main, Fur, 3.6);
                        d.Stroke("M22 79 H36", Fur, 4);
                        d.At(63, 71, .31, 0, () => Paw(d));
                    }
                    break;
                case "desktop":
                    Shape("M40 68 H60 V82 H72 V91 H28 V82 H40Z", p.Main);
                    Shape("M16 12 H84 Q93 12 93 21 V65 Q93 74 84 74 H16 Q7 74 7 65 V21 Q7 12 16 12Z", p.Mist);
                    d.Path("M14 19 H86 V64 H14Z", Jade);
                    d.Oval(51, 37, 13, 13, p.Soft);
                    d.Path("M14 63 V39 Q39 40 56 63 M22 63 Q56 34 85 43 V63", Pine);
                    Charm(d, 71, 53, 46, -12);
                    break;
                case "store":
                    d.Stroke("M31 35 V24 C31 2 69 2 69 24 V35", White, 13);
                    d.Stroke("M31 35 V24 C31 2 69 2 69 24 V35", Fur, 9);
                    Shape("M15 27 H85 L91 81 Q92 92 81 92 H19 Q8 92 9 81Z", p.Main);
                    d.At(50, 60, .51, -11, () => Paw(d));
                    break;
                default: return false;
            }
            return true;
        }

        public override void Rim(Ink d)
        {
            d.Path("M-9 0 H9 Q4 8 -3 4Z", d.P.Main, White, .7);
            d.Path("M-9 0 H9 L-1 2Z", Jade);
        }
    }
}
