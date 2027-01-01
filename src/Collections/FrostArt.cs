using System;
using System.Windows;
using System.Windows.Media;
using static BowCursor.Ink;

namespace BowCursor
{
    internal sealed class FrostArt : PackArt
    {
        public FrostArt() : base("#102449") { }
        static readonly Brush Deep = Color("#183E89");
        static readonly Brush Aqua = Color("#57E8FB");
        static readonly Brush Sky = Color("#4771D7");
        static readonly Brush Lilac = Color("#AD8AF1");
        static readonly Brush Mint = Color("#89FFD1");
        public override bool Angular => true;
        public override Brush Enamel(Palette p) => Fade(p.Main, Sky, 48);
        public override Brush Porcelain(Palette p) => Fade(White, p.Soft, 80);

        static void Shard(Ink d, double x, double y, double scale, double angle, Brush tint, bool detail)
        {
            d.At(x, y, scale, angle, () =>
            {
                const string shard = "M0 -47 L20 -23 V29 L0 40 L-20 29 V-23Z";
                d.Stroke(shard, White, 8);
                d.Path(shard, d.P.Main, d.Line, 4);
                d.Path("M0 -45 L-4 -14 L-18 -23Z", White);
                d.Path("M0 -45 L-4 -14 L18 -23Z", tint);
                d.Path("M-18 -23 L-4 -14 L-4 30 L-18 28Z", d.P.Soft);
                d.Path("M-4 -14 L18 -23 V28 L-4 30Z", Fade(tint, Deep, 90));
                d.Path("M-18 28 L-4 17 L18 28 L0 38Z", d.P.Dark);
                d.Path("M-4 17 L18 28 L0 38Z", tint);
                if (detail)
                {
                    d.Path("M-18 -5 L18 -20 V-13 L-18 4Z M-18 10 L18 -7 V-4 L-18 13Z", Color("#B5FFFFFF"));
                    d.Stroke("M-4 -14 V17 M-17 -22 L-4 -14 L17 -22", White, 2.4);
                }
            });
        }

        public override void Emblem(Ink d, bool detail)
        {
            Shard(d, -24, 11, .67, -30, Lilac, detail);
            Shard(d, 24, 10, .69, 31, Aqua, detail);
            Shard(d, 0, -1, .95, 2, d.P.Main, detail);
            if (detail)
            {
                d.Sparkle(21, -25, 16, 0, White, d.Line);
                d.Sparkle(-14, 8, 21, 0, White, d.Line);
            }
        }

        public override void Ornament(Ink d)
        {
            const string arm = "M0 0 V-42 M-12 -32 L0 -22 L12 -32";
            void Crystal(Brush b, double pen)
            {
                for (int i = 0; i < 6; i++)
                    d.At(0, 0, 1, i * 60, () => d.Stroke(arm, b, pen));
            }
            Crystal(White, 21);
            Crystal(d.Line, 15);
            Crystal(d.P.Main, 7);
            d.Oval(0, 0, 11, 11, White, d.Line, 4);
        }

        public override void IconMark(Ink d, string role, bool detail)
        {
            switch (role)
            {
                case "settings": case "chrome": case "windows": case "mail": case "recycle": case "network":
                    Ornament(d);
                    break;
                case "documents": case "word": case "excel": case "powerpoint":
                    Shard(d, 0, 0, 1, 21, d.P.Accent, detail);
                    break;
                default: Emblem(d, detail); break;
            }
        }

        protected override void Scene(Ink d)
        {
            var p = d.P;
            var dc = d.Dc;
            dc.DrawRectangle(Fade(Color("#0B112F"), Deep, 90), null, new Rect(0, 0, 936, 200));
            const string ribbon = "M90 -27 H960 V30 C801 147 685 -43 561 57 Q406 147 90 -27Z";
            d.Path(ribbon, Fade(Color("#0057FDE3"), Color("#9955F9E3"), 90));
            dc.PushClip(Geometry.Parse(ribbon));
            var glow = Fade(Color("#00217FB3"), Mint, 90);
            for (int i = 0; i < 104; i++)
            {
                double x = 340 + 6 * i, height = 88 + 19 * Math.Sin(.42 * i);
                dc.PushOpacity(.08 + .14 * Math.Pow(Math.Cos(.67 * i), 2));
                dc.DrawLine(new Pen(glow, 6), new Point(x - 30, -10), new Point(x, height));
                dc.Pop();
            }
            dc.Pop();
            d.Path("M170 -38 Q460 101 576 42 C697 -44 768 95 936 5 V26 Q820 85 711 34 Q656 1 567 54 Q427 131 170 -38Z",
                Fade(Color("#353B1886"), Color("#CCA293FE"), 77));
            d.Stroke("M381 81 Q477 104 561 57 C685 -43 801 147 960 30", Color("#99D8FFFE"), 2);
            for (int i = 0; i < 56; i++)
            {
                double x = 340 + 47 * i % 597, y = 12 + i * (i + 11) % 147;
                double r = .8 + .6 * (i % 3);
                d.Oval(x, y, r, r, White);
            }
            d.Path("M136 217 L497 68 L572 138 L610 107 L688 164 L793 143 L864 74 L943 133 V213 H136Z", Deep);
            d.Path("M442 109 L497 68 L541 109 L506 95 L494 110 L486 92Z M818 119 L864 74 L909 108 L879 101 L854 130 L849 99Z", p.Soft);
            d.Path("M405 191 Q487 136 579 159 C715 195 782 116 936 143 V205 H405Z", Fade(p.Main, p.Dark, 90));
            d.Path("M166 203 L361 161 L641 182 L750 161 L918 159 L809 176 L845 200Z", Fade(Deep, p.Dark, 65));
            d.Path("M477 175 L684 179 L807 157 L711 182 L746 188 L652 185Z M818 191 L936 154 V179Z", p.Soft);
            Mark(d, 711, 100, 177, 0, true);
            Charm(d, 553, 104, 65, 17);
            Charm(d, 838, 45, 59, -14);
            d.Sparkle(601, 36, 27, -10, Mint, d.Line);
            d.Sparkle(800, 126, 28, 12, White, d.Line);
        }

        public override void Arrow(PointerArt pen)
        {
            var d = pen.D;
            pen.Shape("M3 3 L49 25 L34 31 L29 45 L21 36 L7 49Z", d.P.Main);
            d.Path("M6 7 L29 26 L10 43Z", White);
            d.Path("M6 7 L43 25 L29 26Z", d.P.Soft);
            d.Path("M29 26 L43 25 L33 30 L28 41 L21 34Z", Deep);
            d.Path("M6 7 L29 26 L24 28Z", Aqua);
        }

        public override void Wait(PointerArt pen)
        {
            var d = pen.D;
            for (int i = 0; i < 6; i++)
                d.At(32, 32, 1, i * 60, () =>
                {
                    pen.Shape("M0 -29 L7 -19 L0 -7 L-7 -19Z", d.P.Main, 2.1);
                    d.Path("M0 -26 L5 -19 L0 -10Z", i % 2 == 0 ? Lilac : Deep);
                    d.Path("M0 -26 L-5 -19 H0Z", White);
                });
            d.Oval(32, 32, 4, 4, White, d.Line, 2.5);
        }

        public override void Cursor(Role role, Ink d)
        {
            var p = d.P;
            var pen = new PointerArt(d);
            switch (role.Key)
            {
                case "NWPen":
                    pen.Shape("M4 59 L13 35 L45 5 L58 6 L57 21 L27 51Z", p.Main);
                    d.Path("M6 57 L15 36 L44 9 L45 17Z", White);
                    d.Path("M6 57 L45 17 L56 9 L55 20 L26 49Z", Fade(Sky, Lilac, 32));
                    d.Path("M6 57 L24 39 L26 49Z", Deep);
                    d.Stroke("M34 22 L44 31", White, 3.2);
                    d.Sparkle(45, 16, 23, 8, White, d.Line);
                    break;
                case "IBeam":
                    const string text = "M18 5 H25 L32 12 L39 5 H46 M32 12 V52 L39 59 H46 M32 52 L25 59 H18";
                    d.Stroke(text, White, 9.5);
                    d.Stroke(text, d.Line, 7);
                    d.Stroke(text, p.Main, 3);
                    d.Path("M32 6 L38 13 L32 20 L26 13Z M32 44 L38 51 L32 58 L26 51Z", p.Soft, d.Line, 2.2);
                    break;
                case "Pin":
                    pen.Shape("M32 60 L9 26 L20 7 H44 L55 26Z", p.Main);
                    d.Path("M12 26 L32 57 L25 26Z", White);
                    d.Path("M39 26 H52 L32 57Z", Deep);
                    d.Path("M25 26 H39 L32 57Z", Sky);
                    d.Path("M20 10 H44 L52 26 H12Z", p.Soft);
                    Charm(d, 32, 19, 28);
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
                d.Path(path, color, d.Line, 4);
            }
            switch (role)
            {
                case "folder":
                case "explorer":
                    Shape("M7 78 V24 L18 13 H36 L46 24 H92 V78Z", p.Dark);
                    d.Path("M14 56 V32 H84 V56Z", White, d.Line, 4);
                    Shape("M6 39 H38 L49 45 H94 L90 74 L78 87 H17Z", p.Main);
                    d.Path("M9 42 H37 L47 47 L29 74Z M47 47 H91 L76 63Z", White);
                    d.Path("M9 42 L29 74 L18 85Z M29 74 L47 47 L49 70Z M49 70 L76 63 L78 85Z", p.Soft);
                    d.Path("M18 85 L29 74 L49 70 L62 85Z M78 85 L76 63 L91 47 L87 73Z", Sky);
                    d.Path("M49 70 L76 63 L78 85 L62 85Z", Lilac);
                    if (role == "explorer")
                    {
                        d.Path("M12 66 H88 L86 74 L76 84 H18Z", Deep, d.Line, 3);
                        d.Stroke("M23 75 H35", White, 4);
                        Mark(d, 63, 49, 56, 0, detail);
                    }
                    else Charm(d, 53, 61, 43);
                    break;
                case "pictures":
                    Shape("M9 16 H91 V76 L82 85 H9Z", p.Mist);
                    d.Path("M16 23 H84 V76 H16Z", Fade(Deep, Lilac, 36));
                    d.Path("M16 71 L39 36 L57 61 L68 49 L84 69 V76 H16Z", p.Main);
                    d.Path("M16 71 L39 36 L34 63 L49 76 H16Z M55 64 L68 49 L67 69 L84 76 H54Z", White);
                    d.Oval(64, 34, 7, 7, Mint);
                    Charm(d, 76, 72, 39);
                    break;
                default: return false;
            }
            return true;
        }

        public override void Rim(Ink d)
        {
            d.Path("M-9 0 H9 L3 4 L-2 2 L-5 7Z", d.P.Main, White, .8);
            d.Path("M-9 0 H-5 V6Z M-2 2 L3 4 L5 0Z", Sky);
        }
    }
}
