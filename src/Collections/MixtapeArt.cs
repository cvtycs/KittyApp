using System;
using System.Windows;
using System.Windows.Media;
using static BowCursor.Ink;

namespace BowCursor
{
    internal sealed class MixtapeArt : PackArt
    {
        public MixtapeArt() : base("#180F37") { }

        static readonly Brush Night = Color("#181036");
        static readonly Brush Violet = Color("#6734BE");
        static readonly Brush Purple = Color("#3E206D");
        static readonly Brush Blue = Color("#648BFF");

        public override Brush Enamel(Palette p) => Fade(p.Main, Violet, 75);
        public override Brush Porcelain(Palette p) => Fade(White, p.Tint, 65);

        public override void Emblem(Ink d, bool detail)
        {
            var p = d.P;
            const string shell = "M-40 -33 H40 Q47 -33 47 -26 V26 Q47 33 40 33 H-40 Q-47 33 -47 26 V-26 Q-47 -33 -40 -33Z";
            d.Stroke(shell, White, 9);
            d.Path(shell, Enamel(p), Night, 4.5);
            d.Path("M-39 -25 H39 V7 L32 14 H-32 L-39 7Z", p.Soft, Night, 3.2);
            d.Path("M-37 -21 H37 V-13 H-37Z", p.Accent);
            d.Path("M-37 -13 H37 V-6 H-37Z", Blue);
            d.Path("M-23 -12 H23 A11 11 0 0 1 23 10 H-23 A11 11 0 0 1 -23 -12Z", d.Line);
            foreach (int side in new[] { -1, 1 })
            {
                d.Oval(22 * side, -1, 7.6, 7.6, White);
                if (detail)
                {
                    d.Oval(22 * side, -1, 3.5, 3.5, d.Line);
                    d.Oval(39 * side, 24, 2.8, 2.8, White);
                }
            }
            d.Path("M-30 32 L-24 19 H24 L30 32Z", p.Accent, Night, 3.3);
            if (detail)
            {
                d.Stroke("M-5 -2 H5 M-31 -28 H16", White, 2.3);
                d.Oval(-15, 26, 3.1, 3.1, Night);
                d.Oval(15, 26, 3.1, 3.1, Night);
            }
        }

        public override void Ornament(Ink d)
        {
            const string note = "M-3 -38 L36 -25 L36 -5 L13 -14 V18 C13 46 -35 51 -35 24 Q-35 2 -3 4Z";
            d.Stroke(note, White, 12);
            d.Path(note, d.P.Accent, Night, 6);
            d.Stroke("M-23 23 Q-21 17 -14 17", White, 5);
        }

        static void Vinyl(Ink d, bool detail)
        {
            var p = d.P;
            d.Oval(0, 0, 43, 43, d.Line, White, 6);
            d.Oval(0, 0, 37, 37, Purple, Violet, 3);
            d.Oval(0, 0, 31, 31, d.Line);
            if (detail)
            {
                d.Oval(0, 0, 26, 26, null, Purple, 3);
                d.Path("M-31 -15 Q-26 -27 -14 -31 L-7 -16 L-14 -7Z M31 15 Q26 27 14 31 L7 16 L14 7Z", Blue);
                d.Stroke("M-37 -16 Q-32 -30 -19 -36", White, 3);
            }
            d.Oval(0, 0, 17, 17, p.Main, p.Accent, 3);
            d.Oval(0, 0, 5, 5, d.Line);
        }

        public override void IconMark(Ink d, string role, bool detail)
        {
            switch (role)
            {
                case "settings": case "chrome": case "windows": case "documents": case "steam": case "network":
                    Vinyl(d, detail);
                    break;
                case "firefox": case "mail": case "pictures":
                    Ornament(d);
                    break;
                default: Emblem(d, detail); break;
            }
        }

        protected override void Scene(Ink d)
        {
            var p = d.P;
            var dc = d.Dc;
            dc.DrawRectangle(Fade(Night, Violet, 90), null, new Rect(0, 0, 936, 200));
            d.Oval(714, 103, 91, 91, Fade(p.Main, p.Accent, 90));
            for (int i = 0; i < 7; i++)
                dc.DrawRectangle(Purple, null, new Rect(606, 48 + i * 12, 215, 1 + .9 * i));
            d.Path("M0 164 L414 98 L443 121 L539 70 L606 121 L641 94 L705 126 L791 111 L815 89 L837 106 L904 69 L936 93 V200 H0Z", Night);
            d.Path("M436 128 L539 70 L535 97 L513 105 L520 90Z M886 113 L904 69 L844 116 L890 88Z", Blue);
            d.Path("M0 129 H936 V200 H0Z", Fade(Purple, Night, 90));
            for (int i = -6; i < 14; i++)
                dc.DrawLine(new Pen(Violet, 2.5), new Point(560 + i * 24, 129), new Point(325 + i * 66, 200));
            foreach (int y in new[] { 129, 136, 146, 160, 181 })
                dc.DrawLine(new Pen(y == 129 ? p.Main : Violet, 2), new Point(0, y), new Point(936, y));
            for (int i = 0; i < 24; i++)
            {
                double x = i * 21 + 424, y = 63 + 38 * Math.Sin(i * 2.63);
                d.Oval(x, y, 1.6, 1.6, White);
            }
            d.At(596, 111, 1.33, -10, () => Vinyl(d, true));
            Mark(d, 715, 108, 182, -9, true);
            Charm(d, 849, 48, 62, 16);
            d.Sparkle(534, 37, 28, 12, p.Main, Night);
            d.Sparkle(816, 119, 31, -6, White, Night);
        }

        public override void Arrow(PointerArt pen)
        {
            var d = pen.D;
            pen.Shape("M3 3 L50 28 L29 34 L32 43 L21 48 L17 39 L7 51Z", Enamel(d.P));
            d.Path("M8 11 L37 27 L19 30 L11 40Z", Night);
            d.Path("M12 19 L23 25 L15 26Z", d.P.Accent);
            d.Stroke("M8 9 L32 22", White, 2.4);
        }

        public override void Wait(PointerArt pen)
        {
            var d = pen.D;
            d.At(32, 32, .62, 0, () => Vinyl(d, true));
            Charm(d, 47, 17, 26, 13);
        }

        public override void Cursor(Role role, Ink d)
        {
            var p = d.P;
            var pen = new PointerArt(d);
            switch (role.Key)
            {
                case "AppStarting":
                    Arrow(pen);
                    d.At(44, 44, .39, 0, () => Vinyl(d, true));
                    break;
                case "Hand":
                    pen.Shape("M14 31 V10 C14 2 26 2 26 10 V23 C27 16 37 17 37 24 C39 19 47 21 47 27 C51 22 57 25 57 31 V38 Q57 45 50 53 V58 H20 L19 53 Q16 50 8 38 C2 31 8 26 14 31Z", p.Mist);
                    d.Stroke("M26 21 V28 M37 23 V29 M47 26 V31 M14 31 L18 36", Night, 2.6);
                    pen.Shape("M18 45 H53 V59 H18Z", Enamel(p));
                    d.Stroke("M21 52 H50", p.Accent, 4);
                    Mark(d, 34, 47, 32);
                    break;
                case "IBeam":
                    const string text = "M18 6 H46 M32 6 V58 M18 58 H46 M38 46 V51 M44 40 V51 M50 44 V51";
                    d.Stroke(text, White, 9.5);
                    d.Stroke(text, Night, 7);
                    d.Stroke(text, p.Main, 3.2);
                    d.Stroke("M38 46 V51 M44 40 V51 M50 44 V51", p.Accent, 3.2);
                    Charm(d, 43, 14, 24, 8);
                    break;
                case "NWPen":
                    // A microphone with a short lead ending at the pen hot spot.
                    d.Stroke("M4 59 L12 55 L18 49", White, 8);
                    d.Stroke("M4 59 L12 55 L18 49", Night, 5);
                    d.Stroke("M5 59 L11 56", p.Accent, 2.5);
                    pen.Shape("M12 47 L34 14 L50 30 L18 53Z", Enamel(p));
                    d.Oval(46, 18, 14.5, 14.5, p.Soft, White, 5);
                    d.Oval(46, 18, 14.5, 14.5, Blue, Night, 3);
                    d.Path("M33 18 Q43 -4 57 9 L38 28Z", p.Accent);
                    d.Stroke("M36 28 L56 8 M23 32 L32 41", Night, 3);
                    d.Stroke("M37 14 L41 10 M27 31 L31 26", White, 2.5);
                    break;
                case "Pin":
                    pen.Shape("M32 60 C28 56 9 40 9 26 A23 23 0 1 1 55 26 C55 40 36 56 32 60Z", Enamel(p));
                    d.At(32, 26, .4, 0, () => Vinyl(d, false));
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
                d.Path(path, color, Night, 4);
            }
            switch (role)
            {
                case "music":
                    d.At(39, 44, .76, 0, () => Vinyl(d, detail));
                    Mark(d, 59, 61, 72, -10, detail);
                    break;
                case "pc":
                case "desktop":
                    Shape("M40 68 H60 V82 H73 V90 H27 V82 H40Z", p.Accent);
                    Shape("M16 12 H84 Q93 12 93 21 V65 Q93 74 84 74 H16 Q7 74 7 65 V21 Q7 12 16 12Z", Enamel(p));
                    d.Path("M14 19 H86 V64 H14Z", Night);
                    if (role == "pc") Mark(d, 50, 42, 55, 0, detail);
                    else
                    {
                        for (int i = 0; i < 9; i++)
                        {
                            int h = 12 + i * 19 % 28;
                            d.Dc.DrawRectangle(i % 2 == 0 ? p.Main : p.Accent, null, new Rect(19 + 7 * i, 60 - h, 5, h));
                        }
                    }
                    break;
                case "folder":
                case "explorer":
                    Shape("M7 79 V24 Q7 14 17 14 H36 L46 24 H82 Q92 24 92 34 V78Z", p.Dark);
                    d.At(57, 43, .75, 0, () => Vinyl(d, detail));
                    Shape("M6 48 Q6 40 14 40 H34 L44 46 H87 Q95 46 94 54 L89 81 Q88 88 78 88 H20 Q10 88 9 80Z", role == "folder" ? Enamel(p) : Porcelain(p));
                    d.Path("M11 56 H91 L90 62 H12Z", Blue);
                    d.Path("M12 64 H90 L89 70 H13Z", p.Accent);
                    if (role == "folder") Mark(d, 56, 63, 53, -7, detail);
                    else Charm(d, 51, 61, 46, 7);
                    break;
                case "user":
                    d.Stroke("M16 51 V43 C16 0 84 0 84 43 V51", White, 16);
                    d.Stroke("M16 51 V43 C16 0 84 0 84 43 V51", Night, 12);
                    d.Stroke("M16 51 V43 C16 0 84 0 84 43 V51", p.Main, 5);
                    Shape("M18 90 Q20 61 50 61 Q80 61 82 90Z", Enamel(p));
                    d.Oval(50, 47, 24, 24, p.Mist, Night, 4);
                    d.Oval(42, 47, 3.5, 5, Night);
                    d.Oval(58, 47, 3.5, 5, Night);
                    d.Stroke("M45 58 Q50 62 55 58", Night, 3);
                    foreach (int side in new[] { -1, 1 }) d.Oval(50 + side * 31, 51, 10, 17, p.Accent, Night, 4);
                    break;
                case "clock":
                    d.At(50, 50, 1, 0, () => Vinyl(d, true));
                    d.Stroke("M50 24 V50 L69 61", Night, 10);
                    d.Stroke("M50 24 V50 L69 61", White, 5);
                    break;
                default: return false;
            }
            return true;
        }

        public override void Rim(Ink d) => d.Path("M-9 0 H9 V2 H-9Z M-7 3 H6 L4 5 H-9Z", d.P.Accent);

        public override void Trim(Ink d, double x, double y, double width, double span)
        {
            for (int i = 0; i < 12 && i * 5 + 28 < span / 2; i++)
            {
                double h = 5 + 9 * Math.Pow(Math.Sin(.84 * i + .4), 2);
                foreach (int sign in new[] { -1, 1 })
                    d.Dc.DrawRectangle(i % 2 == 0 ? d.P.Accent : d.P.Main, null, new Rect(x + sign * (23 + i * 5), y + 6 - h, 3, h));
            }
            Mark(d, x, y, Math.Min(33, width));
        }
    }
}
