using System;
using System.Windows;
using System.Windows.Media;
using static BowCursor.Ink;

namespace BowCursor
{
    internal sealed class HoneyArt : PackArt
    {
        public HoneyArt() : base("#202939") { }
        static readonly Brush Shell = Color("#303D4C");
        static readonly Brush Wing = Color("#B9F6FF");
        static readonly Brush Petal = Color("#FFFBEF");
        static readonly Brush Blush = Color("#FFBFF5");

        public override Brush Enamel(Palette p) => Fade(p.Soft, p.Main, 78);
        public override Brush Porcelain(Palette p) => Fade(White, p.Mist, 78);

        public override void Emblem(Ink d, bool detail)
        {
            var p = d.P;
            var edge = d.Line;
            const string wings = "M-4 -12 C-47 -23 -25 -60 -7 -38 Q0 -30 0 -18 C3 -59 47 -49 30 -26 Q21 -16 3 -12Z";
            d.Stroke(wings, White, 8);
            d.Path(wings, Wing, edge, 4);
            if (detail)
            {
                d.Stroke("M-17 -36 Q-15 -28 -6 -21 M22 -37 Q21 -31 9 -23", White, 4);
                d.Path("M28 0 L48 10 L32 17Z", edge, White, 1.8);
                d.Oval(-15, 34, 5, 6, edge, White, 1.7);
                d.Oval(13, 33, 5, 6, edge, White, 1.7);
            }
            const string body = "M-44 4 Q-41 -22 -12 -22 H9 C53 -22 55 35 8 35 H-13 C-37 35 -47 20 -44 4Z";
            d.Stroke(body, White, detail ? 7 : 10);
            d.Path(body, Enamel(p), edge, detail ? 4 : 5);
            d.Path("M-40 16 Q-23 32 7 28 Q27 27 37 15 Q33 33 4 33 H-12 Q-35 33 -40 16", p.Dark);
            d.Path("M2 -21 Q15 4 4 35 H15 Q28 6 13 -21Z M25 -17 Q38 9 23 32 Q35 27 39 15 Q46 -5 25 -17", Shell);
            d.Path(body, null, edge, detail ? 4 : 5);
            d.Oval(-32, 3, 3.9, 6, edge);
            d.Oval(-6, 3, 3.9, 6, edge);
            d.Stroke("M-23 10 Q-19 16 -15 10", edge, 3.5);
            if (detail)
            {
                d.Oval(-35, 12, 4, 2.7, Blush);
                d.Oval(-3, 12, 4, 2.7, Blush);
                d.Stroke("M-34 -8 Q-31 -14 -22 -14", White, 3.3);
                d.Stroke("M-30 -19 Q-32 -30 -41 -30", edge, 3.4);
                d.Oval(-41, -30, 4.1, 4.1, edge);
                d.Stroke("M-17 -22 Q-16 -32 -8 -33", edge, 3.2);
                d.Oval(-8, -33, 3.6, 3.6, edge);
            }
        }

        public override void Ornament(Ink d)
        {
            const string flower = "M0 -34 C14 -54 34 -35 29 -20 C51 -22 54 7 33 12 C46 32 17 51 3 33 C-12 55 -40 38 -32 17 C-54 15 -52 -12 -35 -17 C-46 -39 -16 -53 0 -34Z";
            d.Stroke(flower, White, 10);
            d.Path(flower, Petal, d.Line, 6);
            d.Oval(0, 0, 18, 18, d.P.Main, d.Line, 5);
            d.Oval(-5, -6, 5, 4, White);
        }

        const string Cell = "M-42 -24 L0 -48 L42 -24 V24 L0 48 L-42 24Z";
        static void Comb(Ink d, double x, double y, double size, Brush fill)
        {
            d.At(x, y, size / 100, 0, () =>
            {
                d.Path(Cell, fill, d.Line, 5);
                d.Stroke("M-30 -17 L0 -34 L15 -26", White, 5);
            });
        }

        public override void IconMark(Ink d, string role, bool detail)
        {
            switch (role)
            {
                case "chrome": case "settings": case "network": case "windows":
                    Ornament(d);
                    break;
                case "documents": case "pictures": case "mail": case "word": case "excel": case "powerpoint":
                    Comb(d, -20, -14, 53, d.P.Accent);
                    Comb(d, 24, -15, 53, d.P.Main);
                    Comb(d, 2, 24, 53, d.P.Soft);
                    break;
                default: Emblem(d, detail); break;
            }
        }

        protected override void Scene(Ink d)
        {
            var p = d.P;
            d.Dc.DrawRectangle(Fade(Color("#152734"), Color("#685020"), 30), null, new Rect(0, 0, 936, 200));
            d.Dc.PushOpacity(.18);
            for (int j = -1; j < 5; j++)
                for (int i = 0; i < 10; i++)
                    d.At(408 + i * 58 + (j % 2) * 29, 11 + 50 * j, .62, 0, () => d.Path(Cell, null, p.Main, 5));
            d.Dc.Pop();
            d.Path("M865 0 H936 V90 Q924 108 913 89 V64 C913 45 902 45 902 59 V72 Q889 91 880 71 V41 Q880 21 866 32 Q856 42 845 32 V18 Q846 10 836 11 H783 Q772 11 766 0Z", Enamel(p), d.Line, 3);
            d.Stroke("M890 57 V67 M923 67 V83", White, 4);
            var path = Geometry.Parse("M623 121 C520 153 505 76 571 68 C623 61 631 147 522 164 C472 172 469 133 442 122");
            var pen = new Pen(p.Soft, 4) { DashStyle = new DashStyle(new double[] { 1.2, 2.4 }, 0), DashCap = PenLineCap.Round };
            d.Dc.DrawGeometry(null, pen, path);
            d.Path("M765 207 Q821 143 896 175 Q833 207 765 207 M770 201 Q798 124 847 109 Q835 161 770 201", p.Accent, d.Line, 3);
            Charm(d, 862, 166, 109, 13);
            Charm(d, 541, 38, 63, -12);
            Charm(d, 610, 191, 78, -8);
            Mark(d, 710, 106, 183, -12, true);
            d.Sparkle(601, 48, 24, 0, White, d.Line);
            d.Sparkle(820, 71, 29, 12, p.Main, d.Line);
        }

        public override void Arrow(PointerArt pen)
        {
            var d = pen.D;
            pen.Shape("M3 3 L45 27 Q51 31 45 34 H31 L38 49 Q41 56 34 58 Q27 60 24 54 L17 39 L10 46 Q5 50 5 43Z", Enamel(d.P));
            d.Path("M7 11 L36 28 L25 26 Q21 26 21 32 V36 Q17 38 16 32 V27 Q12 25 12 30 V35 L9 39Z", White);
            d.Path("M10 15 L26 24 Q22 22 17 25 Q14 27 10 26Z", d.P.Soft);
        }

        public override void Wait(PointerArt pen)
        {
            var d = pen.D;
            for (int i = 0; i < 6; i++)
            {
                double a = i * Math.PI / 3;
                double x = 32 + Math.Cos(a) * 19;
                double y = 32 + Math.Sin(a) * 19;
                d.At(x, y, .225, 0, () => d.Path(Cell, d.Line, White, 14));
                Comb(d, x, y, 22, i == 4 ? d.P.Accent : i < 2 ? d.P.Soft : d.P.Main);
            }
            Charm(d, 32, 32, 24);
        }

        public override void Cursor(Role role, Ink d)
        {
            var p = d.P;
            var pen = new PointerArt(d);
            switch (role.Key)
            {
                case "NWPen":
                    // Honey dipper, with a droplet at the actual pen tip.
                    pen.Shape("M4 59 L10 46 L38 18 Q43 13 47 17 Q52 21 46 27 L18 55Z", p.Soft);
                    d.Stroke("M11 49 L31 29", White, 2.8);
                    d.At(44, 20, 1, 45, () =>
                    {
                        pen.Shape("M-12 -12 Q0 -23 12 -12 V12 Q0 25 -12 12Z", p.Main);
                        for (int i = -1; i <= 1; i++)
                            d.At(0, i * 9, 1, 0, () => d.Path("M-13 -4 H13 Q19 -4 19 0 Q19 4 13 4 H-13 Q-19 4 -19 0 Q-19 -4 -13 -4", p.Main, d.Line, 2.3));
                        d.Stroke("M-10 -9 H1 M-10 0 H1", White, 2.5);
                    });
                    d.Path("M49 32 C49 37 39 45 50 45 C60 45 53 36 53 31", p.Main, d.Line, 2.5);
                    break;
                case "Pin":
                    pen.Shape("M32 60 L9 32 V17 L32 4 L55 17 V32Z", p.Main);
                    Mark(d, 32, 25, 34);
                    break;
                case "Crosshair":
                    d.At(32, 32, .39, 0, () =>
                    {
                        d.Path(Cell, null, White, 19);
                        d.Path(Cell, null, d.Line, 13);
                        d.Path(Cell, null, p.Main, 6);
                    });
                    const string lines = "M32 5 V23 M32 41 V59 M6 32 H23 M41 32 H58";
                    d.Stroke(lines, White, 7);
                    d.Stroke(lines, d.Line, 4);
                    d.Oval(32, 32, 2, 2, p.Main, d.Line, 1.8);
                    Charm(d, 49, 16, 20);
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
                d.Path(path, color, d.Line, 4.3);
            }
            switch (role)
            {
                case "folder":
                case "explorer":
                    Shape("M8 76 V23 Q8 15 16 15 H36 L46 24 H82 Q91 24 91 33 V76Z", p.Dark);
                    d.Path("M16 57 V35 H84 V56Z", White, d.Line, 4);
                    Shape("M7 48 Q7 40 14 40 H87 Q94 40 94 48 L89 80 Q88 88 79 88 H20 Q11 88 10 80Z", role == "folder" ? p.Mist : p.Accent);
                    d.Path("M7 48 Q7 40 14 40 H87 Q94 40 94 48 L93 54 C83 43 84 70 76 63 C69 59 78 53 66 54 C55 55 63 75 54 75 C42 75 53 49 40 53 C31 56 40 66 30 66 Q23 65 23 57 Q22 50 8 55Z", Enamel(p), d.Line, 3.2);
                    if (role == "folder") Mark(d, 65, 49, 55, -9, detail);
                    else Charm(d, 35, 57, 48, 10);
                    break;
                case "recycle":
                case "recycle-full":
                    Shape("M22 24 H78 C98 55 89 92 70 92 H30 C11 92 2 55 22 24Z", role == "recycle" ? p.Tint : p.Main);
                    Shape("M18 10 H82 Q91 10 91 19 Q91 28 82 28 H18 Q9 28 9 19 Q9 10 18 10Z", p.Dark);
                    d.Path("M15 14 H85 V24 H15Z", p.Main);
                    if (role == "recycle-full")
                    {
                        d.Path("M19 29 H81 Q87 39 84 48 Q75 53 73 43 Q70 37 65 43 Q64 57 56 53 C44 51 49 36 42 39 C34 43 42 61 30 61 Q23 60 24 50 Q22 38 15 47Z", p.Soft, d.Line, 3.4);
                        Mark(d, 53, 61, 58, 0, detail);
                    }
                    else Charm(d, 50, 59, 45);
                    break;
                default: return false;
            }
            return true;
        }

        public override void Rim(Ink d)
        {
            d.Path("M-9 0 H9 L5 5 H-5Z", d.P.Main, White, .7);
            d.Path("M-7 0 H5 L1 2 H-4Z", d.P.Soft);
        }
    }
}
