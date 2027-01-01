using System;
using System.Windows;
using System.Windows.Media;
using static BowCursor.Ink;

namespace BowCursor
{
    internal sealed class DotaArt : PackArt
    {
        public DotaArt() : base("#1D1830") { }
        public override bool Angular => true;
        static readonly Brush Brass = Color("#AD7F38");
        static readonly Brush High = Color("#FFF4B1");

        public override Brush Enamel(Palette p) => Fade(p.Main, p.Dark, 65);
        public override Brush Porcelain(Palette p) => Fade(High, p.Accent, 65);

        public override void Emblem(Ink d, bool detail)
        {
            var p = d.P;
            const string stone = "M-45 -38 L-32 -44 L-12 -42 L-7 -45 L-2 -41 L33 -44 L45 -38 L42 -18 L46 -11 L43 1 L45 40 L32 45 L11 42 L3 45 L-37 43 L-45 38 L-42 8 L-46 -6Z";
            d.Path(stone, d.Line, White, detail ? 5 : 10);
            d.Path(stone, Enamel(p), d.Line, detail ? 3 : 6);
            d.Path("M-43 -38 L-28 -44 L15 -42 L38 -43 L26 -37 L-24 -35 L-39 -25Z", p.Soft);
            d.Path("M-42 35 L30 35 L43 12 V40 L0 42 L-35 42Z", p.Dark);
            const string cuts = "M-44 -39 L-31 -37 L-12 -20 L-8 -21 L42 29 L43 42 L28 40 L-6 7 L-10 7 L-40 -25Z M2 -26 L28 -31 L23 -4Z M-28 -1 L-3 23 L-32 29Z";
            d.Path(cuts, d.Line);
            if (!detail) return;
            d.Stroke("M-36 -23 L-11 9 L-7 9 L23 38 M4 -24 L22 -6 M-27 1 L-30 27 L-7 23", p.Soft, 1.3);
            d.Path("M-44 -12 L-31 -8 L-35 -13 L-29 -12 L-44 -21Z M-18 43 L-15 33 L-12 40 L0 36 L-9 42Z M44 -17 L32 -13 L40 -11 L34 -1 L43 -7Z M-4 -43 L-6 -33 L-12 -28 L-8 -37 L-16 -42Z", d.Line);
            d.Stroke("M-26 -34 L-15 -25 M-40 23 L-38 10 M31 -34 L38 -35 M34 -3 L39 12", p.Soft, 1.9);
            d.Path("M-23 13 L-19 18 L-24 18Z M10 -21 L21 -25 L19 -19Z", p.Dark);
        }

        public override void Ornament(Ink d)
        {
            const string gem = "M0 -46 L41 -4 L28 20 L0 45 L-28 20 L-41 -4Z";
            d.Path(gem, Brass, White, 11);
            d.Path(gem, Porcelain(d.P), d.Line, 6);
            d.Path("M0 -31 L25 -3 L0 29 L-25 -3Z", d.P.Main, d.Line, 5);
            d.Path("M0 -28 L0 24 L-21 -3Z", d.P.Soft);
            d.Path("M0 22 L20 -2 L0 -1Z", d.P.Dark);
        }

        public override void IconMark(Ink d, string role, bool detail)
        {
            var p = d.P;
            switch (role)
            {
                case "user":
                    // A horned helmet with a slit for each eye.
                    const string helm = "M-28 -18 L-45 -43 L-46 -7 L-33 10 L-30 30 L0 46 L30 30 L33 10 L46 -7 L45 -43 L28 -18 L0 -33Z";
                    d.Path(helm, d.Line, White, 9);
                    d.Path(helm, Porcelain(p), d.Line, 5);
                    d.Path("M-30 -9 L-16 -23 H16 L30 -9 L25 26 L0 41 L-25 26Z", d.Line);
                    d.Path("M-24 0 L-5 7 L-9 13 L-21 10Z M24 0 L5 7 L9 13 L21 10Z", p.Soft);
                    d.Path("M-16 -20 L0 -29 L16 -20 L0 8Z M-19 20 L0 31 L19 20 L0 39Z", p.Main);
                    break;
                case "network": case "steam": case "paint":
                    const string eye = "M-50 0 Q0 -64 50 0 Q0 64 -50 0Z";
                    d.Path(eye, High, White, 13);
                    d.Path(eye, Porcelain(p), d.Line, 7);
                    d.Oval(0, 0, 24, 25, p.Main, d.Line, 6);
                    d.Path("M0 -21 Q17 1 0 21 Q-17 1 0 -21Z", d.Line);
                    d.Oval(-10, -8, 6, 6, White);
                    break;
                case "explorer": case "settings": case "store":
                    const string shield = "M-38 -28 L0 -44 L38 -28 L32 12 L0 47 L-32 12Z";
                    d.Path(shield, d.Line, White, 10);
                    d.Path(shield, Porcelain(p), d.Line, 5);
                    d.Path("M-29 -21 L0 -33 L29 -21 L22 9 L0 34 L-22 9Z", d.Line);
                    Charm(d, 0, -1, 63);
                    break;
                case "chrome": case "windows": case "vscode": case "firefox":
                case "word": case "excel": case "powerpoint": case "notepad": case "pictures":
                    Charm(d, 0, 0, 76);
                    break;
                default:
                    Mark(d, 0, 0, 88, -4, detail);
                    break;
            }
        }

        public override bool DrawIcon(Ink d, string role, bool detail)
        {
            if (role != "documents") return false;
            // Town Portal scroll and its gem seal.
            var p = d.P;
            const string scroll = "M17 29 V20 Q17 9 28 9 H80 Q92 9 92 22 V29 H77 V79 Q77 91 65 91 H19 Q7 91 7 78 V70 H23 V29Z";
            d.Path(scroll, White, White, 8);
            d.Path(scroll, Porcelain(p), d.Line, 4);
            d.Path("M77 29 V20 Q77 9 82 9 Q92 10 92 21 V29Z M7 70 H55 V78 Q55 90 65 91 H19 Q7 91 7 78Z", Brass, d.Line, 4);
            d.Stroke("M34 25 H62 M34 36 H52", d.Line, 4.5);
            if (detail) d.Stroke("M35 47 H45", Brass, 4);
            d.Path("M60 59 H79 L87 87 L72 82 L59 92Z", p.Main, d.Line, 3.2);
            Charm(d, 68, 57, 48, 6);
            return true;
        }

        protected override void Scene(Ink d)
        {
            var p = d.P;
            var dc = d.Dc;
            dc.DrawRectangle(Fade(Color("#17151B"), Color("#211C33")), null, new Rect(0, 0, 936, 200));
            d.Oval(711, 148, 370, 277, new RadialGradientBrush(((SolidColorBrush)p.Dark).Color, Colors.Transparent));
            // The crest is backlit between two broken ancient towers.
            dc.PushOpacity(.58);
            d.Oval(713, 101, 121, 121, null, p.Main, 2);
            d.Oval(713, 101, 117, 117, null, p.Soft, .75);
            for (int i = 0; i < 32; ++i)
                d.At(713, 101, 1, i * 11.25, () => d.Path("M-4 -106 L0 -115 L4 -106 L0 -89Z",
                    p.Accent, d.Line, 1));
            d.Path("M321 200 L359 149 L382 167 L400 118 L425 150 L469 80 L494 91 L553 62 L579 140 L605 123 L682 200Z " +
                "M753 200 L842 88 L851 134 L874 109 L903 119 L931 52 L945 78 V200Z", p.Dark);
            dc.Pop();
            void Tower(double x, double y, double s, double angle)
            {
                d.At(x, y, s, angle, () =>
                {
                    d.Path("M-34 138 L-21 56 L-34 21 L-14 -14 L-14 15 L0 33 L14 15 V-14 L34 21 L21 56 L34 138Z", d.Line, p.Dark, 2);
                    d.Path("M-31 22 L-18 12 L-12 44 L0 54 L14 42 L23 14 L31 22 L17 57 L0 69 L-19 55Z", p.Dark);
                    d.Path("M-19 71 L0 84 L19 68 L0 102Z M-4 31 L0 37 L3 31 L0 57Z", p.Main);
                    d.Path("M-8 9 L0 -17 L8 9 L0 23Z", p.Main, p.Soft, 2.5);
                    d.Stroke("M-27 21 L-18 44 M26 23 L18 43", p.Accent, 2);
                });
            }
            Tower(509, 79, 1.1, -8);
            Tower(882, 100, .85, 10);
            d.Path("M281 200 L356 164 L391 170 L416 133 L454 181 L465 170 L487 134 L526 173 L549 151 L613 192 L650 181 L719 200Z " +
                "M751 200 L812 160 L835 173 L868 147 L898 139 L922 112 L936 154 V200Z", d.Line);
            for (int i = 0; i < 61; i++)
            {
                double x = 373 + i * 251 % 560, y = 16 + i * 113 % 207;
                d.At(x, y, .35 + i % 4 * .2, 20 + i % 7, () =>
                    d.Path("M0 -7 L2 2 L0 5 L-2 2Z", i % 3 == 0 ? p.Accent : p.Main));
            }
            d.Oval(713, 101, 107, 107, new RadialGradientBrush(((SolidColorBrush)p.Main).Color, Colors.Transparent));
            Mark(d, 713, 101, 157, -6, true);
            Charm(d, 601, 104, 35, -8);
            Charm(d, 824, 104, 35, 8);
        }

        public override void Arrow(PointerArt pen)
        {
            var d = pen.D;
            pen.Shape("M3 3 L45 20 L34 24 L46 33 L28 34 L23 50 L16 36 L12 44Z", Porcelain(d.P));
            d.Path("M5 6 L28 25 L37 21Z M8 13 L14 38 L18 28Z", d.Line);
            d.Path("M10 10 L28 21 L23 23 L30 30 L21 28 L18 34Z", Enamel(d.P), d.Line, 1.7);
            d.Stroke("M21 15 L31 20", High, 1.6);
        }

        public override void Wait(PointerArt pen)
        {
            var d = pen.D;
            pen.Shape("M32 6 L44 14 L60 6 L54 27 L58 33 L46 47 L45 55 L32 61 L19 55 L18 47 L6 33 L10 27 L4 6 L20 14Z", Porcelain(d.P));
            d.Oval(32, 32, 20, 20, Enamel(d.P), d.Line, 3.2);
            d.Oval(32, 32, 15, 15, d.Line, d.P.Soft, 2);
            d.Stroke("M32 21 V32 L41 37", High, 3.8);
            d.Oval(32, 32, 3.2, 3.2, d.P.Main);
            Charm(d, 32, 10, 19);
        }

        public override void Rim(Ink d)
        {
            d.Path("M-9 0 H9 L4 4 L0 7 L-4 4Z", d.P.Accent, d.Line, .7);
            d.Path("M-6 0 H6 L0 5Z", d.P.Main);
            d.Path("M0 5 L-4 0 H0Z", d.P.Dark);
        }
    }
}
